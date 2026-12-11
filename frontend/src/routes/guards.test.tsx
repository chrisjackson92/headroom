import { act, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { UNAUTHENTICATED_EVENT } from "@/lib/api/client";
import { qk } from "@/lib/api/query-keys";
import { mockProblem, mockRoute, problem } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

import { NOT_FOUND_TITLE, PAGES } from "./route-manifest";

describe("RequireAuth (BLU-004 §4.2, T-027)", () => {
  it("sends an anonymous visitor to /login with returnTo", async () => {
    const { router } = renderRoute("/budget/2026-12?x=1", { me: null });
    expect(await screen.findByRole("heading", { level: 1, name: "Sign in" })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe("/login");
    expect(router.state.location.search).toBe("?returnTo=%2Fbudget%2F2026-12%3Fx%3D1");
  });

  it("lets a signed-in user through", async () => {
    renderRoute(PAGES.goals.path);
    expect(await screen.findByRole("heading", { level: 1, name: "Goals" })).toBeInTheDocument();
  });

  it("shows a connection error with retry when the session check fails (not a 401)", async () => {
    server.use(
      mockRoute("get", "/api/auth/csrf", 204, null),
      mockProblem("get", "/api/auth/me", problem(503, "internal_error")),
    );
    const { user } = renderRoute("/dashboard", { me: "unmocked" });
    expect(await screen.findByTestId("auth-bootstrap-retry")).toBeInTheDocument();
    expect(screen.queryByRole("heading", { level: 1 })).not.toBeInTheDocument();

    server.use(mockRoute("get", "/api/auth/me", 200, fixtureMe()));
    await user.click(screen.getByTestId("auth-bootstrap-retry"));
    expect(await screen.findByRole("heading", { level: 1, name: "Dashboard" })).toBeInTheDocument();
  });
});

describe("anonymous visitors on public routes (SPR-001-FE audit advisory)", () => {
  it.each([PAGES.landing.path, PAGES.login.path, PAGES.privacy.path, PAGES.register.path])(
    "%s: a 401 from the bootstrap is 'anonymous', not a redirect",
    async (url) => {
      const { router } = renderRoute(url, { me: null });
      await screen.findByRole("heading", { level: 1 });
      expect(router.state.location.pathname).toBe(url);
      expect(router.state.location.search).toBe("");
    },
  );

  it("an hr:unauthenticated event while anonymous changes nothing", async () => {
    const { router } = renderRoute("/privacy", { me: null });
    await screen.findByRole("heading", { level: 1, name: "Privacy policy" });
    act(() => {
      window.dispatchEvent(new CustomEvent(UNAUTHENTICATED_EVENT));
    });
    expect(router.state.location.pathname).toBe("/privacy");
  });
});

describe("session end while signed in (T-027)", () => {
  it("clears the cache and goes to /login?returnTo= with a notice", async () => {
    const { router, queryClient } = renderRoute("/goals");
    await screen.findByRole("heading", { level: 1, name: "Goals" });
    queryClient.setQueryData(["transactions", "list"], [{ merchant: "Previous user's coffee" }]);
    server.use(mockProblem("get", "/api/auth/me", problem(401, "unauthenticated")));

    act(() => {
      window.dispatchEvent(new CustomEvent(UNAUTHENTICATED_EVENT));
    });

    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/login");
    });
    expect(router.state.location.search).toBe("?returnTo=%2Fgoals&notice=session-ended");
    expect(queryClient.getQueryData(["transactions", "list"])).toBeUndefined();
    expect(queryClient.getQueryData(qk.auth.me())).toBeNull();
  });

  it("does not show the previous user's data to the next user", async () => {
    const { queryClient } = renderRoute("/goals");
    await screen.findByRole("heading", { level: 1, name: "Goals" });
    queryClient.setQueryData(["accounts", "list"], ["Ada's checking"]);
    act(() => {
      window.dispatchEvent(new CustomEvent(UNAUTHENTICATED_EVENT));
    });
    await waitFor(() => {
      expect(queryClient.getQueryCache().findAll({ queryKey: ["accounts"] })).toHaveLength(0);
    });
  });
});

describe("RequireAdmin", () => {
  it("shows the not-found page to a signed-in non-admin", async () => {
    renderRoute("/admin");
    expect(
      await screen.findByRole("heading", { level: 1, name: NOT_FOUND_TITLE }),
    ).toBeInTheDocument();
  });

  it("shows the admin page to an admin", async () => {
    renderRoute("/admin", { me: fixtureMe({ isAdmin: true }) });
    expect(await screen.findByRole("heading", { level: 1, name: "Admin" })).toBeInTheDocument();
  });
});

describe("hydration", () => {
  it("shows the loading placeholder until the session is known", async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    renderRoute("/login", { me: null });
    expect(screen.getByTestId("full-page-skeleton")).toHaveAttribute("aria-busy", "true");
    await screen.findByRole("heading", { level: 1, name: "Sign in" });
    vi.useRealTimers();
  });
});
