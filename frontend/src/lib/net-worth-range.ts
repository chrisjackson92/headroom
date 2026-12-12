/**
 * The date range and view of the net worth history chart, as they live in the URL
 * (BLU-004 §7.3, T-047).
 *
 * Design decisions:
 * - The URL is the source of truth (`?range=6m&view=split`), so a view can be linked and survives
 *   a reload. Anything unrecognised falls back to the default instead of failing.
 * - Every request carries explicit `from`, `to` and `interval` (the server has defaults, the UI
 *   does not rely on them). `to` is today in the USER's time zone, not the browser's.
 * - Longer ranges use coarser buckets so the chart stays readable and the response small:
 *   up to 3 months by day, up to a year by week, longer by month. The server caps at five years.
 *
 * @example
 * ```ts
 * rangeRequest("6m", "2026-12-10"); // { from: "2026-06-10", to: "2026-12-10", interval: "week" }
 * ```
 */
import { shiftMonths } from "@/lib/dates";

import type { NetWorthInterval } from "./api/types";

interface RangeDefinition {
  label: string;
  months: number;
  interval: NonNullable<NetWorthInterval>;
}

export const RANGES = {
  "3m": { label: "3 months", months: 3, interval: "day" },
  "6m": { label: "6 months", months: 6, interval: "week" },
  "1y": { label: "1 year", months: 12, interval: "week" },
  "3y": { label: "3 years", months: 36, interval: "month" },
  "5y": { label: "5 years", months: 60, interval: "month" },
} as const satisfies Record<string, RangeDefinition>;

export type RangeKey = keyof typeof RANGES;
export const RANGE_KEYS = Object.keys(RANGES) as RangeKey[];
export const DEFAULT_RANGE: RangeKey = "1y";

export type HistoryView = "net" | "split";
export const VIEWS: readonly HistoryView[] = ["net", "split"];
export const DEFAULT_VIEW: HistoryView = "net";

export function parseRange(value: string | null): RangeKey {
  return RANGE_KEYS.find((key) => key === value) ?? DEFAULT_RANGE;
}

export function parseView(value: string | null): HistoryView {
  return VIEWS.find((view) => view === value) ?? DEFAULT_VIEW;
}

export interface RangeRequest {
  from: string;
  to: string;
  interval: NonNullable<NetWorthInterval>;
}

/** The explicit query for a range ending on `today` (`YYYY-MM-DD`, in the user's zone). */
export function rangeRequest(range: RangeKey, today: string): RangeRequest {
  const { months, interval } = RANGES[range];
  return { from: shiftMonths(today, -months), to: today, interval };
}
