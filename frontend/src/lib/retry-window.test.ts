import { describe, expect, it } from "vitest";

import { formatRetryWindow } from "./retry-window";

describe("formatRetryWindow", () => {
  it.each([
    [1, "1 second"],
    [45, "45 seconds"],
    [59.2, "60 seconds"],
    [60, "1 minute"],
    [61, "2 minutes"],
    [900, "15 minutes"],
    [3599, "60 minutes"],
    [3600, "1 hour"],
    [86_400, "24 hours"],
  ])("%d s → %s", (seconds, expected) => {
    expect(formatRetryWindow(seconds)).toBe(expected);
  });

  it.each([0, -5, Number.NaN, Number.POSITIVE_INFINITY])("%d reads 'a moment'", (seconds) => {
    expect(formatRetryWindow(seconds)).toBe("a moment");
  });
});
