import { describe, expect, it } from "vitest";

import { toApiError } from "./problem";
import { createQueryClient, shouldRetry, STALE_TIME_MS } from "./query-client";

describe("QueryClient defaults (BLU-004 §3.3)", () => {
  it("never retries 4xx", () => {
    for (const status of [400, 401, 403, 404, 409, 422, 429]) {
      expect(shouldRetry(0, toApiError(status, null))).toBe(false);
    }
  });

  it("retries 5xx and network errors once", () => {
    expect(shouldRetry(0, toApiError(500, null))).toBe(true);
    expect(shouldRetry(1, toApiError(500, null))).toBe(false);
    expect(shouldRetry(0, new TypeError("Failed to fetch"))).toBe(true);
  });

  it("uses a 30 s stale time and no mutation retries", () => {
    const defaults = createQueryClient().getDefaultOptions();
    expect(defaults.queries?.staleTime).toBe(STALE_TIME_MS);
    expect(defaults.queries?.refetchOnWindowFocus).toBe(false);
    expect(defaults.mutations?.retry).toBe(false);
  });
});
