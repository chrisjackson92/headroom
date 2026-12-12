/**
 * The "View as table" body: the SAME rows and series a chart draws, as an accessible table
 * (BLU-004 §7.4). It satisfies the light-mode contrast relief rule and gives screen-reader users
 * every value.
 *
 * **Design decisions:**
 * - Always lists every series, including ones hidden in the chart, so the table is the full data.
 * - Numbers are right-aligned tabular figures (BLU-006 §10). Values are formatted, not computed.
 * - No inner scroll box: a long table simply lengthens the page, so nothing needs a focusable
 *   scroller to be reachable by keyboard (WCAG 2.1.1).
 *
 * Used by: `ChartFrame`.
 *
 * @example
 * ```tsx
 * <ChartTable caption="Net worth by month" rows={rows} series={series} format={formatter} />
 * ```
 * Story: `components/charts/trend-line.stories.tsx`.
 */
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";

import { type ChartRow, type ChartSeries, rowTitle, type ValueFormatter } from "./series";

interface ChartTableProps {
  caption: string;
  /** Header of the first column, e.g. "Date" or "Category". */
  rowHeader?: string | undefined;
  rows: readonly ChartRow[];
  series: readonly ChartSeries[];
  format: ValueFormatter;
  "data-testid"?: string;
}

export function ChartTable({
  caption,
  rowHeader = "Name",
  rows,
  series,
  format,
  "data-testid": testId = "chart-table",
}: ChartTableProps) {
  return (
    <div data-testid={testId}>
      <Table>
        <caption className="sr-only">{caption}</caption>
        <TableHeader className="sticky top-0 bg-surface">
          <TableRow>
            <TableHead scope="col">{rowHeader}</TableHead>
            {series.map((s) => (
              <TableHead key={s.key} scope="col" className="text-right">
                {s.label}
              </TableHead>
            ))}
          </TableRow>
        </TableHeader>
        <TableBody>
          {rows.map((row) => (
            <TableRow key={row.id} data-testid={`${testId}-row`}>
              <TableHead scope="row" className="font-normal text-text-primary">
                {rowTitle(row)}
              </TableHead>
              {series.map((s) => {
                const value = row.values[s.key];
                return (
                  <TableCell key={s.key} className="text-right tabular-nums">
                    {value === undefined ? "—" : format(value, s)}
                  </TableCell>
                );
              })}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}
