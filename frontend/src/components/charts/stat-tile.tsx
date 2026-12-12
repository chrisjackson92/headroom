/**
 * A stat tile: a value, its change, and an optional sparkline (BLU-004 §7.3, "Net worth").
 *
 * **Design decisions:**
 * - The value and delta come from the API; nothing is summed or subtracted here (CON-001 §8).
 * - Direction is never colour alone: an arrow glyph plus the words "up" or "down" for assistive
 *   technology (BLU-006 §4). A missing delta says so instead of showing "$0".
 * - The sparkline is decorative (`aria-hidden`): the same series is available as a full chart
 *   with a table view next to the tile, and its latest value is already the tile's value.
 * - Slot-1 line, 2 px, no axes, no animation (a sparkline is not worth the motion).
 *
 * Used by: Accounts net worth, Dashboard (SPR-005).
 *
 * @example
 * ```tsx
 * <StatTile label="Net worth" value={25400} delta={{ amount: 1200, label: "vs last month" }}
 *           sparkline={[1, 2, 3]} />
 * ```
 * Story: `components/charts/stat-tile.stories.tsx`.
 */
import { Line, LineChart } from "recharts";

import { MoneyText } from "@/components/domain/money-text";
import { formatMoney } from "@/lib/money";

const SPARK_WIDTH = 120;
const SPARK_HEIGHT = 32;

export interface StatDelta {
  /** Change from the API; `null` when there is nothing to compare with yet. */
  amount: number | null;
  /** What it is compared with, e.g. "vs last month". */
  label: string;
}

interface StatTileProps {
  label: string;
  /** Value from the API; `null` while unknown. */
  value: number | null;
  delta?: StatDelta;
  /** Up to 12 points, oldest first. */
  sparkline?: readonly number[];
  "data-testid"?: string;
}

function deltaText(delta: StatDelta): { glyph: string; words: string; text: string } {
  if (delta.amount === null) {
    return { glyph: "", words: "", text: `No comparison ${delta.label} yet` };
  }
  if (delta.amount === 0) return { glyph: "", words: "", text: `No change ${delta.label}` };
  const up = delta.amount > 0;
  return {
    glyph: up ? "↑" : "↓",
    words: up ? "Up " : "Down ",
    text: `${formatMoney(delta.amount, { sign: "never" })} ${delta.label}`,
  };
}

export function StatTile({
  label,
  value,
  delta,
  sparkline,
  "data-testid": testId = "stat-tile",
}: StatTileProps) {
  const change = delta === undefined ? null : deltaText(delta);
  return (
    <article className="grid gap-1" aria-label={label} data-testid={testId}>
      <p className="text-small text-text-secondary">{label}</p>
      <p className="text-heading-xl text-text-primary">
        {value === null ? "—" : <MoneyText amount={value} data-testid={`${testId}-value`} />}
      </p>
      {change !== null && (
        <p className="text-small text-text-secondary" data-testid={`${testId}-delta`}>
          {change.glyph !== "" && <span aria-hidden="true">{change.glyph} </span>}
          {change.words !== "" && <span className="sr-only">{change.words}</span>}
          {change.text}
        </p>
      )}
      {sparkline !== undefined && sparkline.length > 1 && (
        <div aria-hidden="true" className="mt-1" data-testid={`${testId}-sparkline`}>
          <LineChart
            width={SPARK_WIDTH}
            height={SPARK_HEIGHT}
            data={sparkline.map((point, index) => ({ index, point }))}
            accessibilityLayer={false}
          >
            <Line
              dataKey="point"
              type="linear"
              stroke="var(--chart-1)"
              strokeWidth={2}
              dot={false}
              isAnimationActive={false}
            />
          </LineChart>
        </div>
      )}
    </article>
  );
}
