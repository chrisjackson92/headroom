/**
 * Net worth now: the stat tile (value, change versus last month, sparkline) with the assets and
 * liabilities beside it (CON-002 §4 `NetWorthDto`, BLU-004 §7.3, T-046).
 *
 * **Design decisions:**
 * - Every figure is the server's (`/net-worth`); nothing is subtracted or added here.
 * - The sparkline comes from the history endpoint and is optional: if history is still loading
 *   or failed, the tile is complete without it.
 * - Assets and liabilities are a description list, so a screen reader hears each label with
 *   its value.
 *
 * Used by: the Accounts page.
 *
 * @example
 * ```tsx
 * <NetWorthSummary netWorth={data} sparkline={points.map((p) => p.netWorth)} />
 * ```
 * Story: `components/domain/net-worth-summary.stories.tsx`.
 */
import { StatTile } from "@/components/charts/stat-tile";
import type { NetWorthDto } from "@/lib/api/types";

import { MoneyText } from "./money-text";

interface NetWorthSummaryProps {
  netWorth: NetWorthDto;
  /** Up to 12 net worth values, oldest first. */
  sparkline?: readonly number[] | undefined;
}

export function NetWorthSummary({ netWorth, sparkline }: NetWorthSummaryProps) {
  return (
    <section
      aria-label="Net worth"
      className="grid gap-6 rounded-lg border p-5 sm:grid-cols-[1fr_auto]"
      data-testid="net-worth-summary"
    >
      <StatTile
        label="Net worth"
        value={netWorth.netWorth}
        delta={{ amount: netWorth.changeVsLastMonth, label: "vs last month" }}
        {...(sparkline === undefined ? {} : { sparkline })}
      />
      <dl className="grid content-start gap-3 text-body">
        <div>
          <dt className="text-small text-text-secondary">Assets</dt>
          <dd className="text-heading-md text-text-primary">
            <MoneyText amount={netWorth.assets} sign="never" data-testid="net-worth-assets" />
          </dd>
        </div>
        <div>
          <dt className="text-small text-text-secondary">Liabilities</dt>
          <dd className="text-heading-md text-text-primary">
            <MoneyText
              amount={netWorth.liabilities}
              sign="never"
              data-testid="net-worth-liabilities"
            />
          </dd>
        </div>
      </dl>
    </section>
  );
}
