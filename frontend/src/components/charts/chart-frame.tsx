/**
 * The frame every chart lives in: title, filters row, legend, and the "View as table" toggle
 * (BLU-004 §7.4).
 *
 * **Design decisions:**
 * - The table view renders the same `rows` and `series` as the chart, so the two cannot drift.
 * - The legend appears for two or more series and always uses the FULL series list, so hiding a
 *   series never changes any other colour (BLU-004 §7.2).
 * - An optional "Use patterns" switch hands `textured` to the chart so identity does not rely on
 *   colour alone (colour-blind, print and forced-colours readers).
 * - Empty data shows words instead of an empty plot (BLU-006 §6); the title stays so the page
 *   structure holds.
 * - No dual-axis option exists anywhere in the kit (BLU-004 §7.3): one frame, one y-scale.
 *
 * Used by: every chart view. Related: `ChartTable`, `ChartLegend`.
 *
 * @example
 * ```tsx
 * <ChartFrame title="Net worth" rows={rows} series={series} format={fmt} rowHeader="Date">
 *   {() => <TrendArea rows={rows} series={series} format={fmt} label="Net worth" />}
 * </ChartFrame>
 * ```
 * Story: `components/charts/trend-line.stories.tsx`.
 */
import { type ReactNode, useId, useState } from "react";

import { Button } from "@/components/ui/button";

import { ChartLegend } from "./chart-legend";
import { ChartTable } from "./chart-table";
import type { ChartRow, ChartSeries, ValueFormatter } from "./series";

export interface ChartFrameState {
  /** The user switched pattern fills on. */
  textured: boolean;
}

interface ChartFrameProps {
  title: string;
  description?: string;
  headingLevel?: 2 | 3;
  rows: readonly ChartRow[];
  series: readonly ChartSeries[];
  format: ValueFormatter;
  /** Header of the table's first column. */
  rowHeader?: string;
  hidden?: ReadonlySet<string>;
  onToggleSeries?: (key: string) => void;
  /** Filter controls, one row above the chart (BLU-004 §7.4). */
  filters?: ReactNode;
  /** Offer the "Use patterns" switch (bar and area charts). */
  texturable?: boolean;
  emptyMessage?: string;
  children: ReactNode | ((state: ChartFrameState) => ReactNode);
  "data-testid"?: string;
}

interface FrameTitleProps {
  id: string;
  level: 2 | 3;
  title: string;
  description: string | undefined;
}

function FrameTitle({ id, level, title, description }: FrameTitleProps) {
  const Heading = level === 2 ? "h2" : "h3";
  return (
    <div className="min-w-0">
      <Heading id={id} className="text-heading-md text-text-primary">
        {title}
      </Heading>
      {description !== undefined && (
        <p className="mt-1 text-small text-text-secondary">{description}</p>
      )}
    </div>
  );
}

interface ViewControlsProps {
  testId: string;
  asTable: boolean;
  textured: boolean;
  texturable: boolean;
  onToggleTable: () => void;
  onToggleTexture: () => void;
}

/** "Use patterns" (bar and area charts) and "View as table" / "View as chart". */
function ViewControls({
  testId,
  asTable,
  textured,
  texturable,
  onToggleTable,
  onToggleTexture,
}: ViewControlsProps) {
  return (
    <div className="flex flex-wrap gap-2">
      {texturable && !asTable && (
        <Button
          variant="outline"
          size="sm"
          aria-pressed={textured}
          onClick={onToggleTexture}
          data-testid={`${testId}-patterns`}
        >
          Use patterns
        </Button>
      )}
      <Button
        variant="outline"
        size="sm"
        onClick={onToggleTable}
        data-testid={`${testId}-view-toggle`}
      >
        {asTable ? "View as chart" : "View as table"}
      </Button>
    </div>
  );
}

export function ChartFrame({
  title,
  description,
  headingLevel = 2,
  rows,
  series,
  format,
  rowHeader,
  hidden,
  onToggleSeries,
  filters,
  texturable = false,
  emptyMessage = "There’s no data to chart for this range yet.",
  children,
  "data-testid": testId = "chart-frame",
}: ChartFrameProps) {
  const titleId = useId();
  const [asTable, setAsTable] = useState(false);
  const [textured, setTextured] = useState(false);
  const isEmpty = rows.length === 0;
  const chart = typeof children === "function" ? children({ textured }) : children;

  return (
    <section
      aria-labelledby={titleId}
      className="grid gap-4 rounded-lg border bg-surface p-4 md:p-6"
      data-testid={testId}
    >
      <header className="flex flex-wrap items-start justify-between gap-3">
        <FrameTitle id={titleId} level={headingLevel} title={title} description={description} />
        {!isEmpty && (
          <ViewControls
            testId={testId}
            asTable={asTable}
            textured={textured}
            texturable={texturable}
            onToggleTable={() => {
              setAsTable((on) => !on);
            }}
            onToggleTexture={() => {
              setTextured((on) => !on);
            }}
          />
        )}
      </header>
      {filters !== undefined && <div className="flex flex-wrap items-center gap-3">{filters}</div>}
      {isEmpty ? (
        <p className="py-6 text-text-secondary" data-testid={`${testId}-empty`}>
          {emptyMessage}
        </p>
      ) : (
        <>
          <ChartLegend
            series={series}
            hidden={hidden}
            onToggle={onToggleSeries}
            data-testid={`${testId}-legend`}
          />
          {asTable ? (
            <ChartTable
              caption={title}
              rowHeader={rowHeader}
              rows={rows}
              series={series}
              format={format}
              data-testid={`${testId}-table`}
            />
          ) : (
            chart
          )}
        </>
      )}
    </section>
  );
}
