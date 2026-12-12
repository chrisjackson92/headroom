/**
 * Stacked columns: a split that changes over time, e.g. top six categories plus "Other" by month
 * (BLU-004 §7.3). At most seven series; the API folds the rest into a muted "Other".
 *
 * **Design decisions:**
 * - Colour slots follow the API's series order (largest total first, "Other" last in neutral
 *   grey) and never change when a series is hidden (BLU-004 §7.2).
 * - Always shown inside a `ChartFrame` so the legend and "View as table" exist.
 *
 * Used by: Reports › Trends (SPR-007).
 *
 * @example
 * ```tsx
 * <StackedColumns label="Spending by month" rows={rows} series={series} format={fmt} />
 * ```
 * Story: `components/charts/columns.stories.tsx`.
 */
import { ColumnChart, type ColumnChartProps } from "./column-chart";

export function StackedColumns({
  "data-testid": testId = "stacked-columns",
  ...props
}: ColumnChartProps) {
  return <ColumnChart mode="stacked" data-testid={testId} {...props} />;
}
