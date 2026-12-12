/**
 * Calendar dates, months and instants (BLU-004 §1.1, GOV-003 §16, BLU-006 §4).
 *
 * Reading guide:
 * - `parseDate("2026-12-09")` / `parseMonth("2026-12")` — LOCAL calendar values.
 * - `toDateString(date)` / `toMonthString(date)`        — back to API strings.
 * - `formatDate`, `formatListDate`, `formatMonthHeading`, `formatMonthAxis` — display.
 * - `formatInstant(iso, timeZone)`                      — UTC instants in the user's zone.
 *
 * Design decisions:
 * - `new Date("YYYY-MM-DD")` parses as UTC midnight, which is the PREVIOUS day anywhere west of
 *   Greenwich. It is banned by lint; parsing here builds the date from its parts in local time.
 * - Invalid strings throw `RangeError` at the boundary instead of producing "Invalid Date" UI.
 * - "Now" is a parameter (default: the current time) so callers and tests control it.
 *
 * Failure modes: a malformed API value throws; the route error boundary shows a generic error.
 */
import {
  addDays,
  addMonths,
  format,
  isSameDay,
  isSameYear,
  isValid,
  parse,
  subDays,
} from "date-fns";

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/;
const MONTH_PATTERN = /^\d{4}-\d{2}$/;
const DATE_FORMAT = "yyyy-MM-dd";
const MONTH_FORMAT = "yyyy-MM";
/** date-fns `parse` needs a reference date; every field is in the pattern, so any date works. */
const REFERENCE_EPOCH_MS = 0;

/** True for a `YYYY-MM-DD` string that names a real calendar day. */
export function isDateString(value: string): boolean {
  return (
    DATE_PATTERN.test(value) && isValid(parse(value, DATE_FORMAT, new Date(REFERENCE_EPOCH_MS)))
  );
}

/** True for a `YYYY-MM` string that names a real month. */
export function isMonthString(value: string): boolean {
  return (
    MONTH_PATTERN.test(value) && isValid(parse(value, MONTH_FORMAT, new Date(REFERENCE_EPOCH_MS)))
  );
}

/** Parses a CON-001 `Date` as local midnight of that calendar day. */
export function parseDate(value: string): Date {
  if (!isDateString(value)) throw new RangeError(`Not a calendar date (YYYY-MM-DD): ${value}`);
  return parse(value, DATE_FORMAT, new Date(REFERENCE_EPOCH_MS));
}

/** Parses a CON-001 `Month` as local midnight on the first of that month. */
export function parseMonth(value: string): Date {
  if (!isMonthString(value)) throw new RangeError(`Not a month (YYYY-MM): ${value}`);
  return parse(value, MONTH_FORMAT, new Date(REFERENCE_EPOCH_MS));
}

/** Local calendar day → `YYYY-MM-DD`. */
export function toDateString(date: Date): string {
  return format(date, DATE_FORMAT);
}

/** Local calendar month → `YYYY-MM`. */
export function toMonthString(date: Date): string {
  return format(date, MONTH_FORMAT);
}

function asDate(value: Date | string): Date {
  return typeof value === "string" ? parseDate(value) : value;
}

/** `Dec 9` in the current year, `Dec 9, 2025` otherwise (BLU-006 §4). */
export function formatDate(value: Date | string, now: Date = new Date()): string {
  const date = asDate(value);
  return isSameYear(date, now) ? format(date, "MMM d") : format(date, "MMM d, yyyy");
}

/** Lists: `Today`, `Yesterday`, else `formatDate` (BLU-006 §4). */
export function formatListDate(value: Date | string, now: Date = new Date()): string {
  const date = asDate(value);
  if (isSameDay(date, now)) return "Today";
  if (isSameDay(date, subDays(now, 1))) return "Yesterday";
  return formatDate(date, now);
}

/** Headings: `December 2026`. */
export function formatMonthHeading(month: string): string {
  return format(parseMonth(month), "MMMM yyyy");
}

/** Chart axes: `Dec`. */
export function formatMonthAxis(month: string): string {
  return format(parseMonth(month), "MMM");
}

/**
 * A UTC instant (`2026-12-09T15:04:05Z`) in the user's IANA time zone, e.g. `Dec 9, 2026, 7:04 AM`.
 */
export function formatInstant(iso: string, timeZone: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) throw new RangeError(`Not an ISO instant: ${iso}`);
  return new Intl.DateTimeFormat("en-US", {
    timeZone,
    month: "short",
    day: "numeric",
    year: "numeric",
    hour: "numeric",
    minute: "2-digit",
  }).format(date);
}

/** Today's calendar date in the user's IANA time zone, as `YYYY-MM-DD` (not the browser's zone). */
export function todayIn(timeZone: string, now: Date = new Date()): string {
  return new Intl.DateTimeFormat("en-CA", {
    timeZone,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(now);
}

/** A `YYYY-MM-DD` date moved by whole calendar days (negative = earlier). */
export function shiftDate(value: string, days: number): string {
  return toDateString(addDays(parseDate(value), days));
}

/** A `YYYY-MM-DD` date moved by whole calendar months (clamped to month end, like date-fns). */
export function shiftMonths(value: string, months: number): string {
  return toDateString(addMonths(parseDate(value), months));
}
