/**
 * Runs in every time zone via `npm run test:tz` (America/Los_Angeles, Pacific/Auckland,
 * Asia/Tokyo, UTC). The assertions are about LOCAL calendar values, so they must hold in all of
 * them; a UTC-parsing bug shows up as an off-by-one day west (LA) or east (Auckland) of UTC.
 */
import { describe, expect, it } from "vitest";

import {
  formatDate,
  formatInstant,
  formatListDate,
  formatMonthAxis,
  formatMonthHeading,
  isDateString,
  isMonthString,
  parseDate,
  parseMonth,
  shiftDate,
  shiftMonths,
  todayIn,
  toDateString,
  toMonthString,
} from "./dates";

describe("parseDate: local calendar day (BLU-004 §1.1)", () => {
  it("keeps the calendar day in the local zone", () => {
    const date = parseDate("2026-12-09");
    expect(date.getFullYear()).toBe(2026);
    expect(date.getMonth()).toBe(11);
    expect(date.getDate()).toBe(9);
    expect(date.getHours()).toBe(0);
  });

  it.each(["2026-01-01", "2026-12-31", "2024-02-29", "2026-03-08", "2026-11-01", "2026-04-05"])(
    "round-trips %s, including month/year edges and DST changes",
    (value) => {
      expect(toDateString(parseDate(value))).toBe(value);
    },
  );

  it.each(["2026-02-30", "2026-13-01", "2026-12-9", "12/09/2026", "", "2026-12-09T00:00:00Z"])(
    "rejects %j",
    (value) => {
      expect(isDateString(value)).toBe(false);
      expect(() => parseDate(value)).toThrow(RangeError);
    },
  );
});

describe("parseMonth", () => {
  it("is the first of the month at local midnight", () => {
    const month = parseMonth("2026-12");
    expect([month.getFullYear(), month.getMonth(), month.getDate(), month.getHours()]).toEqual([
      2026, 11, 1, 0,
    ]);
  });

  it.each(["2026-01", "2026-12", "2027-03"])("round-trips %s", (value) => {
    expect(toMonthString(parseMonth(value))).toBe(value);
  });

  it.each(["2026-13", "2026-1", "2026-12-01", ""])("rejects %j", (value) => {
    expect(isMonthString(value)).toBe(false);
    expect(() => parseMonth(value)).toThrow(RangeError);
  });
});

describe("display formats (BLU-006 §4)", () => {
  const now = parseDate("2026-12-09");

  it("Dec 9 in the current year, with the year otherwise", () => {
    expect(formatDate("2026-12-09", now)).toBe("Dec 9");
    expect(formatDate("2025-12-09", now)).toBe("Dec 9, 2025");
    expect(formatDate(parseDate("2026-01-01"), now)).toBe("Jan 1");
  });

  it("Today / Yesterday in lists", () => {
    expect(formatListDate("2026-12-09", now)).toBe("Today");
    expect(formatListDate("2026-12-08", now)).toBe("Yesterday");
    expect(formatListDate("2026-12-07", now)).toBe("Dec 7");
    expect(formatListDate("2026-12-31", parseDate("2027-01-01"))).toBe("Yesterday");
  });

  it("months: December 2026 in headings, Dec on axes", () => {
    expect(formatMonthHeading("2026-12")).toBe("December 2026");
    expect(formatMonthAxis("2026-12")).toBe("Dec");
  });
});

describe("formatInstant: UTC instants in the user's zone", () => {
  it.each([
    ["America/Los_Angeles", "Dec 9, 2026, 7:04 AM"],
    ["Pacific/Auckland", "Dec 10, 2026, 4:04 AM"],
    ["UTC", "Dec 9, 2026, 3:04 PM"],
  ])("%s → %s, regardless of the machine zone", (timeZone, expected) => {
    expect(formatInstant("2026-12-09T15:04:05Z", timeZone)).toBe(expected);
  });

  it("rejects garbage", () => {
    expect(() => formatInstant("yesterday", "UTC")).toThrow(RangeError);
  });
});

describe("todayIn and shifting", () => {
  it("names today in the user's zone, not the browser's", () => {
    const instant = new Date(Date.UTC(2026, 11, 10, 2, 30));
    expect(todayIn("America/Los_Angeles", instant)).toBe("2026-12-09");
    expect(todayIn("Asia/Tokyo", instant)).toBe("2026-12-10");
  });

  it("shifts by calendar days and months in every zone", () => {
    expect(shiftDate("2026-03-01", -1)).toBe("2026-02-28");
    expect(shiftDate("2026-12-31", 1)).toBe("2027-01-01");
    expect(shiftMonths("2026-03-31", -1)).toBe("2026-02-28");
    expect(shiftMonths("2026-12-10", -12)).toBe("2025-12-10");
  });
});
