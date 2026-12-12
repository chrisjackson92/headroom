/**
 * Series model and colour assignment shared by every chart (BLU-004 §7.2, §7.3).
 *
 * Design decisions:
 * - **Colour follows the entity, never its rank or its visibility.** A series' slot comes from
 *   its position in the FULL series list (the API's order), so hiding a series through the
 *   legend never repaints the others. Callers pass the full list to every function here.
 * - Colours are CSS variables (`var(--chart-N)`), so light and dark are the selected values in
 *   `styles/globals.css` and no hex literal lives in components. `lib/viz/tokens.ts` mirrors them.
 * - Slots are never cycled: a series beyond slot 8 is the neutral "Other" grey. Charts fold the
 *   tail into "Other" before this point (BLU-004 §7.3).
 *
 * Related: BLU-004 §7, `lib/viz/tokens.ts`.
 *
 * @example
 * ```ts
 * const series = [{ key: "food", label: "Food" }, { key: "other", label: "Other", tone: "muted" }];
 * seriesColor(series, "food"); // "var(--chart-1)"
 * ```
 */

/** How a series is coloured. `slot` = fixed categorical slot; `muted` = "Other"/prior year; `ink` = a net line in primary ink. */
export type SeriesTone = "slot" | "muted" | "ink";

export interface ChartSeries {
  /** Stable key; the entity this colour belongs to. Must not be `__id` or `__label`. */
  key: string;
  /** Name shown in legends, tooltips and tables. */
  label: string;
  /** Defaults to `slot`. */
  tone?: SeriesTone;
}

/** One x-position of a chart: a category, a month, or a date. */
export interface ChartRow {
  id: string;
  /** Short text for the axis, e.g. `Dec`. */
  label: string;
  /** Longer text for tooltips, tables and announcements, e.g. `December 2026`. Defaults to `label`. */
  fullLabel?: string;
  /** Value per series key; money from the API (never computed here). */
  values: Readonly<Record<string, number>>;
}

/** Formats one value for tooltips, tables and announcements. */
export type ValueFormatter = (value: number, series: ChartSeries) => string;

const SLOT_COUNT = 8;
const MUTED_COLOR = "var(--chart-deemphasis)";
const INK_COLOR = "var(--text-primary)";

function toneOf(series: ChartSeries): SeriesTone {
  return series.tone ?? "slot";
}

/** The categorical slot (0-based) of a series, or `null` when it is not a slot series. */
export function seriesSlot(series: readonly ChartSeries[], key: string): number | null {
  // Slots follow position among slot series only, so a muted "Other" never shifts a colour.
  const slotSeries = series.filter((s) => toneOf(s) === "slot");
  const slot = slotSeries.findIndex((s) => s.key === key);
  return slot >= 0 && slot < SLOT_COUNT ? slot : null;
}

/** CSS colour for a series key, from the FULL series list. */
export function seriesColor(series: readonly ChartSeries[], key: string): string {
  const found = series.find((s) => s.key === key);
  if (found?.tone === "ink") return INK_COLOR;
  const slot = seriesSlot(series, key);
  return slot === null ? MUTED_COLOR : `var(--chart-${String(slot + 1)})`;
}

/** Display label of a row for tooltips, tables and announcements. */
export function rowTitle(row: ChartRow): string {
  return row.fullLabel ?? row.label;
}

/** Flat object for Recharts: `{ __id, __label, [seriesKey]: value }`. */
export function toRechartsData(rows: readonly ChartRow[]): Record<string, string | number>[] {
  return rows.map((row) => ({ __id: row.id, __label: row.label, ...row.values }));
}

/** Series that are not hidden, in their original order. */
export function visibleSeries(
  series: readonly ChartSeries[],
  hidden: ReadonlySet<string>,
): ChartSeries[] {
  return series.filter((s) => !hidden.has(s.key));
}

/** One-line announcement for a row: "December 2026: Assets $1,000.00, Liabilities $200.00". */
export function describeRow(
  row: ChartRow,
  series: readonly ChartSeries[],
  format: ValueFormatter,
): string {
  const parts = series.map((s) => {
    const value = row.values[s.key];
    return `${s.label} ${value === undefined ? "no data" : format(value, s)}`;
  });
  return `${rowTitle(row)}: ${parts.join(", ")}`;
}
