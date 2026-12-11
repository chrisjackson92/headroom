import { describe, expect, it } from "vitest";

import { problem } from "@/test/msw-typed";

import { ApiError, parseFieldErrors, toApiError, UNEXPECTED_CODE, unwrap } from "./problem";

describe("toApiError (CON-001 §3)", () => {
  it.each([
    [401, "unauthenticated"],
    [401, "invalid_credentials"],
    [403, "forbidden"],
    [403, "mfa_required_for_action"],
    [404, "not_found"],
    [409, "duplicate_connection"],
    [409, "connection_reauth_required"],
    [500, "internal_error"],
    [502, "provider_unavailable"],
  ])("%i %s keeps status, code, title and traceId", (status, code) => {
    const error = toApiError(status, problem(status, code, { detail: "Detail." }));
    expect(error).toBeInstanceOf(ApiError);
    expect(error.status).toBe(status);
    expect(error.code).toBe(code);
    expect(error.detail).toBe("Detail.");
    expect(error.traceId).toMatch(/^00-/);
    expect(error.fieldErrors).toEqual({});
  });

  it("422 maps errors to fieldErrors with camelCase paths intact (CON-001 §3.1)", () => {
    const body = problem(422, "validation_failed", {
      errors: {
        targetAmount: ["Must be greater than 0."],
        "budgets[2].plannedAmount": ["Must be 0 or more.", "Too many decimals."],
      },
    });
    const error = toApiError(422, body);
    expect(error.code).toBe("validation_failed");
    expect(error.fieldErrors).toEqual({
      targetAmount: ["Must be greater than 0."],
      "budgets[2].plannedAmount": ["Must be 0 or more.", "Too many decimals."],
    });
  });

  it("429 reads Retry-After seconds (CON-001 §6)", () => {
    const error = toApiError(
      429,
      problem(429, "rate_limited"),
      new Headers({ "Retry-After": "30" }),
    );
    expect(error.code).toBe("rate_limited");
    expect(error.retryAfterSeconds).toBe(30);
    expect(toApiError(429, null, new Headers({ "Retry-After": "soon" })).retryAfterSeconds).toBe(
      undefined,
    );
  });

  it.each([
    [400, "bad_request"],
    [401, "unauthenticated"],
    [403, "forbidden"],
    [404, "not_found"],
    [409, "conflict"],
    [422, "validation_failed"],
    [429, "rate_limited"],
    [500, "internal_error"],
    [502, "internal_error"],
    [503, "internal_error"],
    [418, UNEXPECTED_CODE],
  ])("non-JSON %i body falls back to code %s", (status, code) => {
    const error = toApiError(status, "<html>Bad Gateway</html>");
    expect(error.code).toBe(code);
    expect(error.detail).toBeUndefined();
    expect(error.fieldErrors).toEqual({});
  });

  it("empty and malformed bodies never throw", () => {
    expect(toApiError(500, undefined).code).toBe("internal_error");
    expect(toApiError(404, ["not", "an", "object"]).code).toBe("not_found");
    expect(toApiError(422, { code: 42, errors: "nope" }).code).toBe("validation_failed");
  });

  it("classifies client and server errors", () => {
    expect(toApiError(404, null).isClientError).toBe(true);
    expect(toApiError(404, null).isServerError).toBe(false);
    expect(toApiError(500, null).isServerError).toBe(true);
    expect(toApiError(500, null).isClientError).toBe(false);
  });
});

describe("parseFieldErrors", () => {
  it("drops non-array and non-string entries", () => {
    expect(parseFieldErrors({ a: ["ok", 3], b: "x", c: [], d: [null] })).toEqual({ a: ["ok"] });
    expect(parseFieldErrors(null)).toEqual({});
  });
});

describe("unwrap", () => {
  it("returns data for 2xx", () => {
    expect(unwrap({ data: { id: 1 }, response: new Response(null, { status: 200 }) })).toEqual({
      id: 1,
    });
  });

  it("throws ApiError for non-2xx", () => {
    const response = new Response(null, { status: 404 });
    expect(() => unwrap({ error: problem(404, "not_found"), response })).toThrow(ApiError);
  });
});
