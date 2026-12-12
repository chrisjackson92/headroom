import { describe, expect, it } from "vitest";

import { problem } from "@/test/msw-typed";

import {
  actionErrorMessage,
  errorMessage,
  errorReference,
  GENERIC_ACTION_ERROR,
  GENERIC_LOAD_ERROR,
} from "./error-messages";
import { toApiError } from "./problem";

describe("actionErrorMessage", () => {
  it("states the server's retry window for 429, never a fixed one", () => {
    const headers = new Headers({ "Retry-After": "900" });
    const error = toApiError(429, problem(429, "rate_limited"), headers);
    expect(actionErrorMessage(error)).toBe("Too many attempts. Try again in 15 minutes.");
  });

  it("429 without Retry-After asks to wait", () => {
    expect(actionErrorMessage(toApiError(429, problem(429, "rate_limited")))).toBe(
      "Too many attempts. Wait a moment, then try again.",
    );
  });

  it("maps known codes and falls back to a generic message", () => {
    expect(actionErrorMessage(toApiError(403, problem(403, "demo_restricted")))).toBe(
      "Not available in the demo.",
    );
    expect(actionErrorMessage(toApiError(500, problem(500, "internal_error")))).toBe(
      GENERIC_ACTION_ERROR,
    );
    expect(actionErrorMessage(new TypeError("Failed to fetch"))).toBe(GENERIC_ACTION_ERROR);
  });
});

describe("connection codes (CON-002 §3)", () => {
  it.each([
    ["real_linking_disabled", 403, "isn’t turned on"],
    ["mfa_required_for_action", 403, "two-step verification"],
    ["connection_reauth_required", 409, "reconnected"],
    ["duplicate_connection", 409, "already linked"],
    ["provider_unavailable", 502, "temporarily unavailable"],
  ])("%s has its own plain-language message", (code, status, fragment) => {
    expect(actionErrorMessage(toApiError(status, problem(status, code)))).toContain(fragment);
  });
});

describe("load messages", () => {
  it("keep their behaviour", () => {
    expect(errorMessage(new Error("x"))).toBe(GENERIC_LOAD_ERROR);
    expect(errorReference(toApiError(500, problem(500, "internal_error")))).toMatch(/^00-/);
    expect(errorReference(toApiError(404, problem(404, "not_found")))).toBeUndefined();
  });
});
