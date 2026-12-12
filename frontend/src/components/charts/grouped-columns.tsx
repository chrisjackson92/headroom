/**
 * Grouped columns: this year vs last (emphasis) or income vs expense plus a net line on the SAME
 * single axis (BLU-004 §7.3).
 *
 * **Design decisions:**
 * - Series with `tone: "muted"` (prior year) are grey; a series with `tone: "ink"` becomes the
 *   net line in primary ink. Income and expense are slots 1 and 2, never green and red.
 * - There is no way to request a second axis (VER-001 U-4).
 *
 * Used by: Reports › Year over year, Income (SPR-007).
 *
 * @example
 * ```tsx
 * <GroupedColumns label="This year and last year" rows={rows} series={series} format={fmt} />
 * ```
 * Story: `components/charts/columns.stories.tsx`.
 */
import { ColumnChart, type ColumnChartProps } from "./column-chart";

export function GroupedColumns({
  "data-testid": testId = "grouped-columns",
  ...props
}: ColumnChartProps) {
  return <ColumnChart mode="grouped" data-testid={testId} {...props} />;
}
