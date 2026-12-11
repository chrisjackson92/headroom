import { http, HttpResponse } from "msw/http";
import createClient from "openapi-fetch";
import { afterEach, describe, expect, it, vi } from "vitest";

import { mockProblem, mockRoute, problem } from "@/test/msw-typed";
import { server } from "@/test/server";

import {
  api,
  API_ACTIVITY_EVENT,
  CSRF_HEADER,
  csrfMiddleware,
  isLoginPath,
  readCookie,
  UNAUTHENTICATED_EVENT,
  unauthenticatedMiddleware,
} from "./client";
import { ApiError, unwrap } from "./problem";

/**
 * Test-only route used to exercise every HTTP method through the real middleware. The API
 * schema has only GET routes; this is a fake endpoint, not an API DTO.
 */
interface EchoOperation {
  parameters: { query?: never; header?: never; path?: never; cookie?: never };
  requestBody?: never;
  responses: { 204: { headers: Record<string, unknown>; content?: never } };
}
interface EchoPaths {
  "/echo": Record<"get" | "put" | "post" | "delete" | "options" | "head" | "patch", EchoOperation>;
}

const TOKEN = "csrf-token-value";

function captureHeaders(): { seen: Map<string, string | null> } {
  const seen = new Map<string, string | null>();
  server.use(
    http.all("/echo", ({ request }) => {
      seen.set(request.method, request.headers.get(CSRF_HEADER));
      return new HttpResponse(null, { status: 204 });
    }),
  );
  return { seen };
}

afterEach(() => {
  window.history.pushState({}, "", "/");
});

describe("CSRF middleware (CON-001 §2.2)", () => {
  const echo = createClient<EchoPaths>({ baseUrl: window.location.origin });
  echo.use(csrfMiddleware);

  it("sends X-XSRF-TOKEN on unsafe methods only", async () => {
    document.cookie = `XSRF-TOKEN=${TOKEN}; path=/`;
    const { seen } = captureHeaders();

    await echo.GET("/echo");
    await echo.HEAD("/echo");
    await echo.OPTIONS("/echo");
    await echo.POST("/echo");
    await echo.PUT("/echo");
    await echo.PATCH("/echo");
    await echo.DELETE("/echo");

    expect(seen.get("GET")).toBeNull();
    expect(seen.get("HEAD")).toBeNull();
    expect(seen.get("OPTIONS")).toBeNull();
    expect(seen.get("POST")).toBe(TOKEN);
    expect(seen.get("PUT")).toBe(TOKEN);
    expect(seen.get("PATCH")).toBe(TOKEN);
    expect(seen.get("DELETE")).toBe(TOKEN);
  });

  it("sends an empty header when the cookie is missing (the API then rejects it)", async () => {
    const { seen } = captureHeaders();
    await echo.POST("/echo");
    expect(seen.get("POST")).toBe("");
  });

  it("the app client does not send the header on GET", async () => {
    document.cookie = `XSRF-TOKEN=${TOKEN}; path=/`;
    let header: string | null = "unset";
    server.use(
      http.get("/health/live", ({ request }) => {
        header = request.headers.get(CSRF_HEADER);
        return HttpResponse.text("Healthy");
      }),
    );
    await api.GET("/health/live", { parseAs: "text" });
    expect(header).toBeNull();
  });
});

describe("401 middleware (BLU-004 §3.2)", () => {
  function listen() {
    const listener = vi.fn();
    window.addEventListener(UNAUTHENTICATED_EVENT, listener);
    return {
      listener,
      stop: () => {
        window.removeEventListener(UNAUTHENTICATED_EVENT, listener);
      },
    };
  }

  it("dispatches hr:unauthenticated on 401 away from /login", async () => {
    window.history.pushState({}, "", "/dashboard");
    server.use(mockProblem("get", "/health/ready", problem(401, "unauthenticated")));
    const { listener, stop } = listen();
    await api.GET("/health/ready", { parseAs: "text" });
    stop();
    expect(listener).toHaveBeenCalledTimes(1);
  });

  it.each(["/login", "/login/mfa"])("does not dispatch on %s", async (path) => {
    window.history.pushState({}, "", path);
    server.use(mockProblem("get", "/health/ready", problem(401, "invalid_credentials")));
    const { listener, stop } = listen();
    await api.GET("/health/ready", { parseAs: "text" });
    stop();
    expect(listener).not.toHaveBeenCalled();
  });

  it("ignores non-401 responses", async () => {
    window.history.pushState({}, "", "/dashboard");
    server.use(mockProblem("get", "/health/ready", problem(403, "forbidden")));
    const { listener, stop } = listen();
    await api.GET("/health/ready", { parseAs: "text" });
    stop();
    expect(listener).not.toHaveBeenCalled();
  });

  it("does not treat a 401 invalid_credentials (wrong password in a form) as an ended session", async () => {
    window.history.pushState({}, "", "/settings/security");
    server.use(mockProblem("get", "/health/ready", problem(401, "invalid_credentials")));
    const { listener, stop } = listen();
    await api.GET("/health/ready", { parseAs: "text" });
    stop();
    expect(listener).not.toHaveBeenCalled();
  });

  it("treats a 401 with a non-JSON body as an ended session", async () => {
    window.history.pushState({}, "", "/dashboard");
    server.use(
      http.get("/health/ready", () => new HttpResponse("<html>nope</html>", { status: 401 })),
    );
    const { listener, stop } = listen();
    await api.GET("/health/ready", { parseAs: "text" });
    stop();
    expect(listener).toHaveBeenCalledTimes(1);
  });

  it("announces server contact (idle timer) for non-401 responses only", async () => {
    window.history.pushState({}, "", "/dashboard");
    const contact = vi.fn();
    window.addEventListener(API_ACTIVITY_EVENT, contact);
    server.use(mockRoute("get", "/health/live", 200, "Healthy"));
    await api.GET("/health/live", { parseAs: "text" });
    expect(contact).toHaveBeenCalledTimes(1);
    server.use(mockProblem("get", "/health/live", problem(401, "unauthenticated")));
    await api.GET("/health/live", { parseAs: "text" });
    window.removeEventListener(API_ACTIVITY_EVENT, contact);
    expect(contact).toHaveBeenCalledTimes(1);
  });

  it("is exported for composition", () => {
    expect(unauthenticatedMiddleware.onResponse).toBeTypeOf("function");
  });
});

describe("end to end through the client: Problem Details → ApiError", () => {
  it.each([
    [401, "unauthenticated"],
    [403, "forbidden"],
    [404, "not_found"],
    [409, "conflict"],
    [429, "rate_limited"],
    [500, "internal_error"],
  ])("%i %s", async (status, code) => {
    window.history.pushState({}, "", "/login");
    server.use(mockProblem("get", "/health/ready", problem(status, code)));
    const result = await api.GET("/health/ready", { parseAs: "text" });
    expect(() => unwrap(result)).toThrow(expect.objectContaining({ status, code }) as ApiError);
  });

  it("422 field errors survive the round trip", async () => {
    server.use(
      mockProblem(
        "get",
        "/health/ready",
        problem(422, "validation_failed", { errors: { email: ["Enter an email address."] } }),
      ),
    );
    const result = await api.GET("/health/ready", { parseAs: "text" });
    try {
      unwrap(result);
      expect.unreachable();
    } catch (error) {
      expect(error).toBeInstanceOf(ApiError);
      expect((error as ApiError).fieldErrors).toEqual({ email: ["Enter an email address."] });
    }
  });

  it("a non-JSON 503 body becomes internal_error", async () => {
    server.use(mockRoute("get", "/health/ready", 503, "Unhealthy"));
    const result = await api.GET("/health/ready", { parseAs: "text" });
    expect(() => unwrap(result)).toThrow(
      expect.objectContaining({ status: 503, code: "internal_error" }) as ApiError,
    );
  });

  it("returns data on success", async () => {
    server.use(mockRoute("get", "/health/live", 200, "Healthy"));
    expect(unwrap(await api.GET("/health/live", { parseAs: "text" }))).toBe("Healthy");
  });
});

describe("helpers", () => {
  it("readCookie decodes and tolerates spacing", () => {
    expect(readCookie("XSRF-TOKEN", "a=1; XSRF-TOKEN=abc%3D%3D; b=2")).toBe("abc==");
    expect(readCookie("missing", "a=1")).toBeNull();
  });

  it("isLoginPath matches /login and sub-routes only", () => {
    expect(isLoginPath("/login")).toBe(true);
    expect(isLoginPath("/login/mfa")).toBe(true);
    expect(isLoginPath("/loginhelp")).toBe(false);
    expect(isLoginPath("/dashboard")).toBe(false);
  });
});
