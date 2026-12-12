/**
 * The shared plot area under every Recharts chart: responsive sizing, the tooltip, keyboard point
 * navigation and the live-region readout (BLU-004 §7.4, BLU-006 §11).
 *
 * **Design decisions:**
 * - Keyboard access is a real, visually hidden `<input type="range">` (a slider over the data
 *   points): it is natively focusable and announced, so no ARIA role is invented. Arrow keys
 *   (and Home/End) move a "current point"; its values are written into a polite live region AND
 *   shown as visible text under the plot, so sighted keyboard users and screen-reader users get
 *   the same information. Escape clears it. The painted SVG is `aria-hidden`: the table view is
 *   its accessible twin.
 * - Recharts' own `accessibilityLayer` is off: two competing keyboard models would double-announce.
 * - `initialDimension` makes the chart render before the first measurement (and under jsdom,
 *   which has no layout) so tests and Storybook see real marks.
 * - Animation is off for `prefers-reduced-motion` and capped at 400 ms otherwise (BLU-006 §9).
 * - Money is only formatted here, never computed (CON-001 §8).
 *
 * Used by: every chart in `components/charts`. This is where Recharts is wired; nothing else in
 * the app imports it (VER-001 Q-8).
 *
 * @example
 * ```tsx
 * <ChartCanvas label="Net worth" rows={rows} series={series} hidden={hidden} format={fmt}>
 *   {(plot) => <LineChart data={plot.data}>{plot.tooltip}</LineChart>}
 * </ChartCanvas>
 * ```
 * Story: `components/charts/trend-line.stories.tsx`.
 */
import { type KeyboardEvent, type ReactElement, useMemo, useState } from "react";
import { ResponsiveContainer, Tooltip, type TooltipContentProps } from "recharts";

import { useReducedMotion } from "@/hooks/use-reduced-motion";
import { cn } from "@/lib/cn";

import {
  type ChartRow,
  type ChartSeries,
  describeRow,
  rowTitle,
  seriesColor,
  toRechartsData,
  type ValueFormatter,
  visibleSeries,
} from "./series";

const DEFAULT_HEIGHT = 280;
const INITIAL_WIDTH = 640;
/** Chart enter animation cap (BLU-006 §9). */
export const ANIMATION_MS = 400;
/** Axis text: secondary ink, 12 px, tabular figures (BLU-004 §7.4). */
export const AXIS_TICK = { fill: "var(--text-secondary)", fontSize: 12 } as const;
export const GRID_STROKE = "var(--grid)";
export const AXIS_STROKE = "var(--axis)";

/** What a chart receives from the canvas. */
export interface PlotContext {
  data: Record<string, string | number>[];
  visible: ChartSeries[];
  /** Id of the row the keyboard is on, or `null`. */
  activeId: string | null;
  animate: boolean;
  /** Axis tick text for a row id. */
  tickLabel: (id: string) => string;
  tooltip: ReactElement;
}

interface ChartCanvasProps {
  /** Accessible name, e.g. the chart title. */
  label: string;
  rows: readonly ChartRow[];
  /** The FULL series list (colours never depend on what is hidden). */
  series: readonly ChartSeries[];
  hidden?: ReadonlySet<string>;
  format: ValueFormatter;
  height?: number;
  children: (plot: PlotContext) => ReactElement;
  "data-testid"?: string;
}

interface TooltipBodyProps extends Partial<TooltipContentProps> {
  rows: readonly ChartRow[];
  series: readonly ChartSeries[];
  format: ValueFormatter;
}

function readId(entry: unknown): string | null {
  if (typeof entry !== "object" || entry === null || !("__id" in entry)) return null;
  return typeof entry.__id === "string" ? entry.__id : null;
}

/** Tooltip listing every visible series at the hovered x, with exact formatted values. */
function TooltipBody({ active, payload, rows, series, format }: TooltipBodyProps) {
  const first = payload?.[0];
  if (active !== true || first === undefined) return null;
  const id = readId(first.payload);
  const row = rows.find((r) => r.id === id);
  if (row === undefined) return null;
  return (
    <div
      className="rounded-md border bg-popover p-3 text-small text-popover-foreground shadow-md"
      data-testid="chart-tooltip"
    >
      <p className="mb-1 font-medium">{rowTitle(row)}</p>
      <ul className="grid gap-1">
        {payload?.map((entry) => {
          const key = String(entry.dataKey);
          const found = series.find((s) => s.key === key);
          if (found === undefined || typeof entry.value !== "number") return null;
          return (
            <li key={key} className="flex items-center gap-2">
              <span
                aria-hidden="true"
                className="size-2.5 shrink-0 rounded-sm"
                style={{ background: seriesColor(series, key) }}
              />
              <span className="text-text-secondary">{found.label}</span>
              <span className="ml-auto pl-4 tabular-nums">{format(entry.value, found)}</span>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

const MOVE_KEYS: Readonly<Record<string, -1 | 1>> = {
  ArrowRight: 1,
  ArrowDown: 1,
  ArrowLeft: -1,
  ArrowUp: -1,
};

/** The next keyboard index for a key, or `undefined` when the key is not navigation. */
function nextIndex(key: string, current: number | null, count: number): number | null | undefined {
  if (key === "Escape") return null;
  if (key === "Home") return 0;
  if (key === "End") return count - 1;
  const step = MOVE_KEYS[key];
  if (step === undefined) return undefined;
  const from = current ?? (step === 1 ? -1 : count);
  return Math.min(count - 1, Math.max(0, from + step));
}

export function ChartCanvas({
  label,
  rows,
  series,
  hidden = new Set<string>(),
  format,
  height = DEFAULT_HEIGHT,
  children,
  "data-testid": testId = "chart-canvas",
}: ChartCanvasProps) {
  const reduced = useReducedMotion();
  const [index, setIndex] = useState<number | null>(null);
  const data = useMemo(() => toRechartsData(rows), [rows]);
  const labels = useMemo(() => new Map(rows.map((r) => [r.id, r.label])), [rows]);
  const visible = visibleSeries(series, hidden);
  const activeRow = index === null ? undefined : rows[index];

  const onKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    const next = nextIndex(event.key, index, rows.length);
    if (next === undefined) return;
    event.preventDefault();
    setIndex(next);
  };

  const plot: PlotContext = {
    data,
    visible,
    activeId: activeRow?.id ?? null,
    animate: !reduced,
    tickLabel: (id) => labels.get(id) ?? id,
    tooltip: (
      <Tooltip
        isAnimationActive={false}
        cursor={{ stroke: AXIS_STROKE }}
        content={(props: TooltipContentProps) => (
          <TooltipBody {...props} rows={rows} series={visible} format={format} />
        )}
      />
    ),
  };

  return (
    <div className="grid gap-2" data-testid={testId}>
      <div
        className={cn(
          "relative rounded-md outline-offset-4 focus-within:outline-2",
          "focus-within:outline-primary [&_svg]:overflow-visible",
        )}
        data-testid={`${testId}-plot`}
      >
        <input
          type="range"
          className="sr-only"
          min={0}
          max={Math.max(0, rows.length - 1)}
          step={1}
          value={index ?? 0}
          aria-label={`${label}. Use the arrow keys to move between points.`}
          aria-valuetext={
            activeRow === undefined ? undefined : describeRow(activeRow, visible, format)
          }
          onChange={(event) => {
            setIndex(Number(event.target.value));
          }}
          onKeyDown={onKeyDown}
          onFocus={() => {
            setIndex((current) => current ?? 0);
          }}
          onBlur={() => {
            setIndex(null);
          }}
          data-testid={`${testId}-slider`}
        />
        <div aria-hidden="true">
          <ResponsiveContainer
            width="100%"
            height={height}
            initialDimension={{ width: INITIAL_WIDTH, height }}
          >
            {children(plot)}
          </ResponsiveContainer>
        </div>
      </div>
      <p
        role="status"
        className="min-h-6 text-small tabular-nums text-text-secondary"
        data-testid={`${testId}-readout`}
      >
        {activeRow === undefined ? "" : describeRow(activeRow, visible, format)}
      </p>
    </div>
  );
}
