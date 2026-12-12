/**
 * Area chart for a single series over time (BLU-004 §7.3, "Net worth history").
 *
 * **Design decisions:**
 * - One series, categorical slot 1, a 2 px edge over a translucent fill; the baseline is zero so
 *   a negative net worth is drawn below it honestly.
 * - Single y-axis; there is no way to ask this component for a second one.
 * - `textured` swaps the fill for a pattern (colour-blind, print and forced-colours readers).
 *
 * Used by: Accounts net worth history. Pair with `ChartFrame` for the table view.
 *
 * @example
 * ```tsx
 * <TrendArea label="Net worth" rows={rows} series={[{ key: "netWorth", label: "Net worth" }]} format={fmt} />
 * ```
 * Story: `components/charts/trend-area.stories.tsx`.
 */
import { useId } from "react";
import { Area, AreaChart, CartesianGrid, ReferenceLine, XAxis, YAxis } from "recharts";

import { formatMoneyCompact } from "@/lib/money";

import { ANIMATION_MS, AXIS_STROKE, AXIS_TICK, ChartCanvas, GRID_STROKE } from "./chart-canvas";
import { type ChartRow, type ChartSeries, seriesColor, type ValueFormatter } from "./series";
import { patternPrefix, seriesFill, TexturePatterns } from "./texture-patterns";

const Y_AXIS_WIDTH = 56;
const FILL_OPACITY = 0.2;

export interface TrendAreaProps {
  label: string;
  rows: readonly ChartRow[];
  /** One series. */
  series: readonly ChartSeries[];
  format: ValueFormatter;
  textured?: boolean;
  height?: number;
  "data-testid"?: string;
}

export function TrendArea({
  label,
  rows,
  series,
  format,
  textured = false,
  height,
  "data-testid": testId = "trend-area",
}: TrendAreaProps) {
  const prefix = patternPrefix(useId());
  return (
    <ChartCanvas
      label={label}
      rows={rows}
      series={series}
      format={format}
      {...(height === undefined ? {} : { height })}
      data-testid={testId}
    >
      {(plot) => (
        <AreaChart data={plot.data} accessibilityLayer={false} margin={{ right: 12, top: 8 }}>
          {textured && <TexturePatterns prefix={prefix} series={series} />}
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
          {plot.visible.map((s) => (
            <Area
              key={s.key}
              dataKey={s.key}
              name={s.label}
              type="linear"
              stroke={seriesColor(series, s.key)}
              strokeWidth={2}
              fill={seriesFill(prefix, series, s.key, textured)}
              fillOpacity={textured ? 1 : FILL_OPACITY}
              isAnimationActive={plot.animate}
              animationDuration={ANIMATION_MS}
            />
          ))}
        </AreaChart>
      )}
    </ChartCanvas>
  );
}
