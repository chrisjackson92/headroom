/**
 * Which series the user has hidden through the legend (BLU-004 §7.2).
 *
 * Design decisions:
 * - State is the set of HIDDEN keys, not the visible list, and colours come from the full series
 *   list (`seriesColor`), so hiding one series never repaints another.
 * - The last visible series cannot be hidden: an empty plot explains nothing.
 *
 * @example
 * ```tsx
 * const { hidden, toggle } = useSeriesVisibility(series);
 * <ChartLegend series={series} hidden={hidden} onToggle={toggle} />
 * ```
 */
import { useCallback, useState } from "react";

import type { ChartSeries } from "./series";

export interface SeriesVisibility {
  hidden: ReadonlySet<string>;
  toggle: (key: string) => void;
}

export function useSeriesVisibility(series: readonly ChartSeries[]): SeriesVisibility {
  const [hidden, setHidden] = useState<ReadonlySet<string>>(new Set());
  const toggle = useCallback(
    (key: string) => {
      setHidden((current) => {
        const next = new Set(current);
        if (next.has(key)) {
          next.delete(key);
          return next;
        }
        const visibleCount = series.filter((s) => !current.has(s.key)).length;
        if (visibleCount <= 1) return current;
        next.add(key);
        return next;
      });
    },
    [series],
  );
  return { hidden, toggle };
}
