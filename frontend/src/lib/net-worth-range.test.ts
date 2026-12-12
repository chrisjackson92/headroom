import { describe, expect, it } from "vitest";

import { parseRange, parseView, RANGE_KEYS, rangeRequest } from "./net-worth-range";

describe("parseRange and parseView", () => {
  it("accepts known values and falls back for anything else", () => {
    expect(parseRange("6m")).toBe("6m");
    expect(parseRange("forever")).toBe("1y");
    expect(parseRange(null)).toBe("1y");
    expect(parseView("split")).toBe("split");
    expect(parseView("pie")).toBe("net");
    expect(parseView(null)).toBe("net");
  });
});

describe("rangeRequest", () => {
  it("always returns explicit from, to and interval", () => {
    expect(rangeRequest("6m", "2026-12-10")).toEqual({
      from: "2026-06-10",
      to: "2026-12-10",
      interval: "week",
    });
    expect(rangeRequest("3m", "2026-12-10").interval).toBe("day");
    expect(rangeRequest("5y", "2026-12-10")).toEqual({
      from: "2021-12-10",
      to: "2026-12-10",
      interval: "month",
    });
  });

  it("clamps month ends and never exceeds five years", () => {
    expect(rangeRequest("3m", "2026-05-31").from).toBe("2026-02-28");
    for (const key of RANGE_KEYS) {
      const { from } = rangeRequest(key, "2026-12-10");
      expect(from >= "2021-12-10").toBe(true);
    }
  });
});
