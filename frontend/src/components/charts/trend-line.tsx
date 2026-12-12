/**
 * Line chart for a trend over time: one or more series on a SINGLE y-axis (BLU-004 §7.3).
 *
 * **Design decisions:**
 * - No dual axis, by construction: the component has exactly one `YAxis`.
 * - 2 px lines. Markers (≥ 8 px) only when there are few points; dense series (a year of days)
 *   show a marker on the hovered or keyboard-focused point instead (BLU-004 §7.4).
 * - A crosshair plus a tooltip listing every series at that x; arrow keys move the same point.
 * - Colours come from the full series list, so hiding a series never repaints another.
 *
 * Used by: net worth assets-vs-liabilities, income vs expense net line (via `GroupedColumns`).
 *
 * @example
 * ```tsx
 * <TrendLine label="Assets and liabilities" rows={rows} series={series} format={fmt} />
 * ```
 * Story: `components/charts/trend-line.stories.tsx`.
 */
import { CartesianGrid, Line, LineChart, ReferenceLine, XAxis, YAxis } from "recharts";

import { formatMoneyCompact } from "@/lib/money";

import { ANIMATION_MS, AXIS_STROKE, AXIS_TICK, ChartCanvas, GRID_STROKE } from "./chart-canvas";
import { type ChartRow, type ChartSeries, seriesColor, type ValueFormatter } from "./series";

/** Above this many points, per-point markers would be noise. */
const MAX_MARKED_POINTS = 31;
const MARKER_RADIUS = 4;
const Y_AXIS_WIDTH = 56;

export interface TrendLineProps {
  label: string;
  rows: readonly ChartRow[];
  series: readonly ChartSeries[];
  hidden?: ReadonlySet<string>;
  format: ValueFormatter;
  height?: number;
  "data-testid"?: string;
}

export function TrendLine({
  label,
  rows,
  series,
  hidden,
  format,
  height,
  "data-testid": testId = "trend-line",
}: TrendLineProps) {
  const marked = rows.length <= MAX_MARKED_POINTS;
  return (
    <ChartCanvas
      label={label}
      rows={rows}
      series={series}
      {...(hidden === undefined ? {} : { hidden })}
      format={format}
      {...(height === undefined ? {} : { height })}
      data-testid={testId}
    >
      {(plot) => (
        <LineChart data={plot.data} accessibilityLayer={false} margin={{ right: 12, top: 8 }}>
          <CartesianGrid stroke={GRID_STROKE} vertical={false} />
          <XAxis
            dataKey="__id"
            tickFormatter={plot.tickLabel}
            tick={AXIS_TICK}
            stroke={AXIS_STROKE}
            tickLine={false}
            interval="preserveStartEnd"
            minTickGap={32}
          />
          <YAxis
            tickFormatter={formatMoneyCompact}
            tick={AXIS_TICK}
            width={Y_AXIS_WIDTH}
            axisLine={false}
            tickLine={false}
          />
          {plot.tooltip}
          {plot.activeId !== null && <ReferenceLine x={plot.activeId} stroke={AXIS_STROKE} />}
          {plot.visible.map((s) => {
            const color = seriesColor(series, s.key);
            return (
              <Line
                key={s.key}
                dataKey={s.key}
                name={s.label}
                type="linear"
                stroke={color}
                strokeWidth={2}
                dot={
                  marked
                    ? { r: MARKER_RADIUS, fill: color, stroke: "var(--surface)", strokeWidth: 2 }
                    : false
                }
                activeDot={{ r: MARKER_RADIUS + 1, fill: color, stroke: "var(--surface)" }}
                isAnimationActive={plot.animate}
                animationDuration={ANIMATION_MS}
              />
            );
          })}
        </LineChart>
      )}
    </ChartCanvas>
  );
}
