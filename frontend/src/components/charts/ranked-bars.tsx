/**
 * Ranked horizontal bars: compare parts and rank them, largest first, with an optional marker
 * tick per bar such as the budget (BLU-004 §7.3, "Spending by category").
 *
 * **Design decisions:**
 * - One hue (slot 1). The first slot series draws the bars; a series with `tone: "ink"` draws a
 *   tick at its value on the same scale. Rows arrive already ranked by the API.
 * - Each bar carries its value as a direct label, so the number is readable without hovering.
 * - Long category names are cut with an ellipsis on the axis only; the tooltip, the table view
 *   and the keyboard readout always carry the full name.
 * - The marker's x-position is chart scaling (value × pixels-per-unit of its own bar), never a
 *   financial figure (GOV-003 §16).
 *
 * Used by: Dashboard and Reports spending by category (SPR-005/007).
 *
 * @example
 * ```tsx
 * <RankedBars label="Spending by category" rows={rows} series={series} format={fmt} />
 * ```
 * Story: `components/charts/ranked-bars.stories.tsx`.
 */
import { Bar, BarChart, CartesianGrid, LabelList, Rectangle, XAxis, YAxis } from "recharts";

import { formatMoneyCompact } from "@/lib/money";

import { ANIMATION_MS, AXIS_STROKE, AXIS_TICK, ChartCanvas, GRID_STROKE } from "./chart-canvas";
import { type ChartRow, type ChartSeries, seriesColor, type ValueFormatter } from "./series";

const ROW_HEIGHT = 36;
const CHART_PADDING = 32;
const LABEL_WIDTH = 120;
const LABEL_MAX_CHARS = 16;
const VALUE_LABEL_ROOM = 72;
const BAR_RADIUS: [number, number, number, number] = [0, 4, 4, 0];
const MARKER_OVERHANG = 3;

export interface RankedBarsProps {
  label: string;
  rows: readonly ChartRow[];
  /** The bar series first; an optional `tone: "ink"` series is the marker. */
  series: readonly ChartSeries[];
  format: ValueFormatter;
  "data-testid"?: string;
}

interface BarShape {
  x: number;
  y: number;
  width: number;
  height: number;
  value: number;
  marker: number | undefined;
}

function isNumber(value: unknown): value is number {
  return typeof value === "number" && Number.isFinite(value);
}

/** The numeric geometry of a bar, or `null` when Recharts passed something unexpected. */
function readGeometry(props: object): Omit<BarShape, "value" | "marker"> | null {
  const { x, y, width, height } = props as Record<string, unknown>;
  if (!isNumber(x) || !isNumber(y) || !isNumber(width) || !isNumber(height)) return null;
  return { x, y, width, height };
}

/** Narrows the loosely typed props Recharts hands to a custom `shape`. */
function toBarShape(props: unknown, markerKey: string | undefined): BarShape | null {
  if (typeof props !== "object" || props === null) return null;
  const geometry = readGeometry(props);
  if (geometry === null) return null;
  const { value, payload } = props as { value?: unknown; payload?: Record<string, unknown> };
  const rawMarker = markerKey === undefined ? undefined : payload?.[markerKey];
  return {
    ...geometry,
    value: isNumber(value) ? value : 0,
    marker: isNumber(rawMarker) ? rawMarker : undefined,
  };
}

function truncate(text: string): string {
  return text.length > LABEL_MAX_CHARS ? `${text.slice(0, LABEL_MAX_CHARS - 1)}…` : text;
}

export function RankedBars({
  label,
  rows,
  series,
  format,
  "data-testid": testId = "ranked-bars",
}: RankedBarsProps) {
  const barSeries = series.find((s) => s.tone !== "ink");
  const markerSeries = series.find((s) => s.tone === "ink");
  if (barSeries === undefined) return null;
  const barColor = seriesColor(series, barSeries.key);
  // The scale must reach the markers too, or a tick beyond the longest bar would be clipped.
  const maxValue = Math.max(0, ...rows.flatMap((row) => Object.values(row.values)));

  /** Marker tick: placed by the bar's own scale (pixels per unit), so no second scale exists. */
  const renderShape = (props: unknown) => {
    const shape = toBarShape(props, markerSeries?.key);
    if (shape === null) return <g />;
    const tickX =
      shape.marker !== undefined && shape.value > 0
        ? shape.x + (shape.marker * shape.width) / shape.value
        : null;
    return (
      <g>
        <Rectangle {...shape} fill={barColor} radius={BAR_RADIUS} />
        {tickX !== null && (
          <line
            x1={tickX}
            x2={tickX}
            y1={shape.y - MARKER_OVERHANG}
            y2={shape.y + shape.height + MARKER_OVERHANG}
            stroke="var(--text-primary)"
            strokeWidth={2}
            data-testid="ranked-bars-marker"
          />
        )}
      </g>
    );
  };

  return (
    <ChartCanvas
      label={label}
      rows={rows}
      series={series}
      format={format}
      height={rows.length * ROW_HEIGHT + CHART_PADDING}
      data-testid={testId}
    >
      {(plot) => (
        <BarChart
          data={plot.data}
          layout="vertical"
          accessibilityLayer={false}
          margin={{ right: VALUE_LABEL_ROOM, top: 4 }}
        >
          <CartesianGrid stroke={GRID_STROKE} horizontal={false} />
          <XAxis
            type="number"
            domain={[0, maxValue]}
            tickFormatter={formatMoneyCompact}
            tick={AXIS_TICK}
            stroke={AXIS_STROKE}
            tickLine={false}
          />
          <YAxis
            type="category"
            dataKey="__id"
            tickFormatter={(id: string) => truncate(plot.tickLabel(id))}
            tick={AXIS_TICK}
            width={LABEL_WIDTH}
            axisLine={false}
            tickLine={false}
          />
          {plot.tooltip}
          <Bar
            dataKey={barSeries.key}
            name={barSeries.label}
            shape={renderShape}
            isAnimationActive={plot.animate}
            animationDuration={ANIMATION_MS}
          >
            <LabelList
              dataKey={barSeries.key}
              position="right"
              fill="var(--text-primary)"
              fontSize={12}
              formatter={(value: unknown) => (isNumber(value) ? format(value, barSeries) : "")}
            />
          </Bar>
        </BarChart>
      )}
    </ChartCanvas>
  );
}
