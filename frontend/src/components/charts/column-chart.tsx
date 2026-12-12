/**
 * Shared column-chart body behind `StackedColumns` and `GroupedColumns` (BLU-004 §7.3, §7.4).
 *
 * **Design decisions:**
 * - Marks per BLU-004 §7.4: thin columns, 4 px rounded data ends anchored at the baseline, and a
 *   2 px surface-coloured gap between adjacent columns and between stacked segments.
 * - Stacked: only the TOP visible segment is rounded, so the stack reads as one column.
 * - A series with `tone: "ink"` is drawn as a line over the columns on the SAME y-axis
 *   (the income-vs-expense net line, BLU-004 §7.3). There is no second axis anywhere.
 * - Hidden series are removed from the plot but keep their colour assignment.
 *
 * Used by: `StackedColumns`, `GroupedColumns`.
 *
 * @example
 * ```tsx
 * <ColumnChart mode="grouped" label="Income vs expense" rows={rows} series={series} format={fmt} />
 * ```
 */
import { useId } from "react";
import { Bar, CartesianGrid, ComposedChart, Line, ReferenceLine, XAxis, YAxis } from "recharts";

import { formatMoneyCompact } from "@/lib/money";

import { ANIMATION_MS, AXIS_STROKE, AXIS_TICK, ChartCanvas, GRID_STROKE } from "./chart-canvas";
import { type ChartRow, type ChartSeries, seriesColor, type ValueFormatter } from "./series";
import { patternPrefix, seriesFill, TexturePatterns } from "./texture-patterns";

const Y_AXIS_WIDTH = 56;
const BAR_GAP = 2;
const CATEGORY_GAP = "30%";
const TOP_RADIUS: [number, number, number, number] = [4, 4, 0, 0];
const NO_RADIUS: [number, number, number, number] = [0, 0, 0, 0];

export interface ColumnChartProps {
  label: string;
  rows: readonly ChartRow[];
  series: readonly ChartSeries[];
  hidden?: ReadonlySet<string>;
  format: ValueFormatter;
  textured?: boolean;
  height?: number;
  "data-testid"?: string;
}

interface InternalProps extends ColumnChartProps {
  mode: "stacked" | "grouped";
}

export function ColumnChart({
  mode,
  label,
  rows,
  series,
  hidden,
  format,
  textured = false,
  height,
  "data-testid": testId = "column-chart",
}: InternalProps) {
  const prefix = patternPrefix(useId());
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
      {(plot) => {
        const bars = plot.visible.filter((s) => s.tone !== "ink");
        const lines = plot.visible.filter((s) => s.tone === "ink");
        const topKey = bars[bars.length - 1]?.key;
        return (
          <ComposedChart
            data={plot.data}
            accessibilityLayer={false}
            barGap={BAR_GAP}
            barCategoryGap={CATEGORY_GAP}
            margin={{ right: 12, top: 8 }}
          >
            {textured && <TexturePatterns prefix={prefix} series={series} />}
            <CartesianGrid stroke={GRID_STROKE} vertical={false} />
            <XAxis
              dataKey="__id"
              tickFormatter={plot.tickLabel}
              tick={AXIS_TICK}
              stroke={AXIS_STROKE}
              tickLine={false}
            />
            <YAxis
              tickFormatter={formatMoneyCompact}
              tick={AXIS_TICK}
              width={Y_AXIS_WIDTH}
              axisLine={false}
              tickLine={false}
            />
            {plot.tooltip}
            {plot.activeId !== null && (
              <ReferenceLine x={plot.activeId} stroke={AXIS_STROKE} strokeDasharray="3 3" />
            )}
            {bars.map((s) => (
              <Bar
                key={s.key}
                dataKey={s.key}
                name={s.label}
                {...(mode === "stacked" ? { stackId: "stack" } : {})}
                fill={seriesFill(prefix, series, s.key, textured)}
                stroke="var(--surface)"
                strokeWidth={BAR_GAP}
                radius={mode === "grouped" || s.key === topKey ? TOP_RADIUS : NO_RADIUS}
                isAnimationActive={plot.animate}
                animationDuration={ANIMATION_MS}
              />
            ))}
            {lines.map((s) => (
              <Line
                key={s.key}
                dataKey={s.key}
                name={s.label}
                type="linear"
                stroke={seriesColor(series, s.key)}
                strokeWidth={2}
                dot={{ r: 4, fill: seriesColor(series, s.key), stroke: "var(--surface)" }}
                isAnimationActive={plot.animate}
                animationDuration={ANIMATION_MS}
              />
            ))}
          </ComposedChart>
        );
      }}
    </ChartCanvas>
  );
}
