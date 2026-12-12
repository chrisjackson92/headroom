/**
 * Legend for a chart with two or more series (BLU-004 §7.4).
 *
 * **Design decisions:**
 * - Identity is never colour alone: every entry has its name in text next to the swatch.
 * - With `onToggle` each entry is a button (`aria-pressed`) that hides or shows its series.
 *   Colours come from the full list, so hiding never repaints the others (BLU-004 §7.2).
 * - A single series is named by the chart title, so the legend renders nothing for < 2 series.
 *
 * Used by: `ChartFrame`.
 *
 * @example
 * ```tsx
 * <ChartLegend series={series} hidden={hidden} onToggle={toggle} />
 * ```
 * Story: `components/charts/trend-line.stories.tsx`.
 */
import { cn } from "@/lib/cn";

import { type ChartSeries, seriesColor } from "./series";

interface ChartLegendProps {
  series: readonly ChartSeries[];
  hidden?: ReadonlySet<string> | undefined;
  /** When set, entries are toggle buttons. */
  onToggle?: ((key: string) => void) | undefined;
  "data-testid"?: string;
}

function Swatch({ color, off }: { color: string; off: boolean }) {
  return (
    <span
      aria-hidden="true"
      className={cn("size-3 shrink-0 rounded-sm border border-transparent", off && "border-axis")}
      style={{ background: off ? "transparent" : color }}
    />
  );
}

export function ChartLegend({
  series,
  hidden = new Set<string>(),
  onToggle,
  "data-testid": testId = "chart-legend",
}: ChartLegendProps) {
  if (series.length < 2) return null;
  return (
    <ul
      aria-label="Legend"
      className="flex flex-wrap gap-x-4 gap-y-1 text-small text-text-secondary"
      data-testid={testId}
    >
      {series.map((s) => {
        const off = hidden.has(s.key);
        const content = (
          <>
            <Swatch color={seriesColor(series, s.key)} off={off} />
            <span className={cn(off && "line-through")}>{s.label}</span>
          </>
        );
        return (
          <li key={s.key} data-testid={`${testId}-item-${s.key}`}>
            {onToggle === undefined ? (
              <span className="inline-flex items-center gap-2">{content}</span>
            ) : (
              <button
                type="button"
                aria-pressed={!off}
                onClick={() => {
                  onToggle(s.key);
                }}
                className="inline-flex min-h-6 items-center gap-2 rounded-sm px-1 hover:text-text-primary"
                data-testid={`${testId}-toggle-${s.key}`}
              >
                {content}
              </button>
            )}
          </li>
        );
      })}
    </ul>
  );
}
