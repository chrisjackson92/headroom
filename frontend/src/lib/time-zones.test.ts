import { afterEach, describe, expect, it, vi } from "vitest";

import { detectTimeZone, listTimeZones } from "./time-zones";

afterEach(() => {
  vi.restoreAllMocks();
});

describe("time zones", () => {
  it("lists IANA zones sorted, including the detected one", () => {
    const zones = listTimeZones();
    expect(zones).toContain("America/New_York");
    expect(zones).toContain(detectTimeZone());
    expect([...zones].sort((a, b) => a.localeCompare(b))).toEqual(zones);
  });

  it("always includes the requested zone, even when the browser omits it", () => {
    vi.spyOn(Intl, "supportedValuesOf").mockReturnValue(["Europe/Paris"]);
    expect(listTimeZones("UTC")).toEqual(["Europe/Paris", "UTC"]);
  });

  it("falls back to the one zone when the list is unsupported", () => {
    vi.spyOn(Intl, "supportedValuesOf").mockImplementation(() => {
      throw new RangeError("unsupported");
    });
    expect(listTimeZones("Asia/Tokyo")).toEqual(["Asia/Tokyo"]);
  });

  it("detects 'UTC' when the browser cannot say", () => {
    vi.spyOn(Intl, "DateTimeFormat").mockImplementation(() => {
      throw new Error("no intl");
    });
    expect(detectTimeZone()).toBe("UTC");
  });
});
