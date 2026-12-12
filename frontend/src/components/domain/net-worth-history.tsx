/**
 * Net worth over time: an area chart, switchable to assets against liabilities, with a date range
 * filter and a table view (CON-002 §4, BLU-004 §7.3, T-047).
 *
 * **Design decisions:**
 * - Presentational: the range and view come in as props (the route keeps them in the URL) and the
 *   points are the API's, plotted as given. No figure is computed here (CON-001 §8).
 * - "Net worth" is one series (slot 1, area); "Assets and liabilities" is two series (slots 1 and
 *   2, lines) on the same axis. The table view renders the same rows and series as the chart.
 * - The filters are two groups of toggle buttons (`aria-pressed`) in one row above the chart
 *   (BLU-004 §7.4). The current choice is always spelled out, never colour alone.
 *
 * Used by: the Accounts page.
 *
 * @example
 * ```tsx
 * <NetWorthHistory points={history} range="1y" view="net" onRange={setRange} onView={setView} />
 * ```
 * Story: `components/domain/net-worth-history.stories.tsx`.
 */
import { ChartFrame } from "@/components/charts/chart-frame";
import type { ChartRow, ChartSeries, ValueFormatter } from "@/components/charts/series";
import { TrendArea } from "@/components/charts/trend-area";
import { TrendLine } from "@/components/charts/trend-line";
import { useSeriesVisibility } from "@/components/charts/use-series-visibility";
import { Button } from "@/components/ui/button";
import type { NetWorthPointDto } from "@/lib/api/types";
import { formatDate } from "@/lib/dates";
import { formatMoney } from "@/lib/money";
import { type HistoryView, RANGE_KEYS, RANGES, type RangeKey, VIEWS } from "@/lib/net-worth-range";

const NET_SERIES: ChartSeries[] = [{ key: "netWorth", label: "Net worth" }];
const SPLIT_SERIES: ChartSeries[] = [
  { key: "assets", label: "Assets" },
  { key: "liabilities", label: "Liabilities" },
];
const VIEW_LABELS = { net: "Net worth", split: "Assets and liabilities" } as const;

const formatValue: ValueFormatter = (value) => formatMoney(value, { sign: "auto" });

function toRows(points: readonly NetWorthPointDto[]): ChartRow[] {
  return points.map((point) => ({
    id: point.date,
    label: formatDate(point.date),
    values: {
      netWorth: point.netWorth,
      assets: point.assets,
      liabilities: point.liabilities,
    },
  }));
}

interface ToggleGroupProps<T extends string> {
  label: string;
  options: readonly { value: T; label: string }[];
  current: T;
  onSelect: (value: T) => void;
  testId: string;
}

function ToggleGroup<T extends string>({
  label,
  options,
  current,
  onSelect,
  testId,
}: ToggleGroupProps<T>) {
  return (
    <div role="group" aria-label={label} className="flex flex-wrap gap-2" data-testid={testId}>
      {options.map((option) => (
        <Button
          key={option.value}
          variant={option.value === current ? "default" : "outline"}
          size="sm"
          aria-pressed={option.value === current}
          className="max-md:min-h-11"
          onClick={() => {
            onSelect(option.value);
          }}
          data-testid={`${testId}-${option.value}`}
        >
          {option.label}
        </Button>
      ))}
    </div>
  );
}

interface NetWorthHistoryProps {
  points: readonly NetWorthPointDto[];
  range: RangeKey;
  view: HistoryView;
  onRange: (range: RangeKey) => void;
  onView: (view: HistoryView) => void;
}

export function NetWorthHistory({ points, range, view, onRange, onView }: NetWorthHistoryProps) {
  const series = view === "net" ? NET_SERIES : SPLIT_SERIES;
  const { hidden, toggle } = useSeriesVisibility(series);
  const rows = toRows(points);
  const title = "Net worth over time";
  return (
    <ChartFrame
      title={title}
      description={`${VIEW_LABELS[view]}, last ${RANGES[range].label.toLowerCase()}`}
      rows={rows}
      series={series}
      format={formatValue}
      rowHeader="Date"
      hidden={hidden}
      onToggleSeries={toggle}
      texturable={view === "net"}
      emptyMessage="There’s no net worth history for this range yet. It builds up as your accounts sync."
      filters={
        <div className="flex flex-wrap gap-x-6 gap-y-3">
          <ToggleGroup
            label="Date range"
            options={RANGE_KEYS.map((key) => ({ value: key, label: RANGES[key].label }))}
            current={range}
            onSelect={onRange}
            testId="history-range"
          />
          <ToggleGroup
            label="Chart view"
            options={VIEWS.map((value) => ({ value, label: VIEW_LABELS[value] }))}
            current={view}
            onSelect={onView}
            testId="history-view"
          />
        </div>
      }
      data-testid="net-worth-history"
    >
      {({ textured }) =>
        view === "net" ? (
          <TrendArea
            label={title}
            rows={rows}
            series={series}
            format={formatValue}
            textured={textured}
          />
        ) : (
          <TrendLine
            label={title}
            rows={rows}
            series={series}
            hidden={hidden}
            format={formatValue}
          />
        )
      }
    </ChartFrame>
  );
}
