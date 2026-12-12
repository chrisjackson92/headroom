/**
 * Accounts by type and net worth (CON-002 §4, BLU-004 §6.1, T-046, T-047).
 *
 * **Design decisions:**
 * - Loading, error, empty and data states come from `DataBoundary`, separately for the net worth
 *   tile and the account list, so one failing request does not blank the other.
 * - Every total is from `/net-worth`; this page adds nothing up (CON-001 §8).
 * - Hidden accounts are fetched only when "Show hidden accounts" is on.
 * - With no accounts at all the way forward is linking one, so the empty state points to
 *   Settings › Linked accounts (Plaid's script is not loaded here).
 * - The sparkline asks for 12 weekly points ending today in the user's time zone, with explicit
 *   `from`, `to` and `interval`.
 *
 * Route: `PAGES.accounts` in route-manifest.ts (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { useState } from "react";
import { Link } from "react-router";

import { AccountGroups } from "@/components/domain/account-groups";
import { DataBoundary } from "@/components/domain/data-boundary";
import { EmptyState } from "@/components/domain/empty-state";
import { NetWorthSummary } from "@/components/domain/net-worth-summary";
import { PageHeader } from "@/components/layout/page-header";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import {
  useAccounts,
  useNetWorth,
  useNetWorthHistory,
  useUpdateAccount,
} from "@/hooks/api/use-accounts";
import { useCurrentUser } from "@/hooks/use-auth";
import { shiftDate, todayIn } from "@/lib/dates";

import { PAGES } from "../route-manifest";

import { NetWorthHistorySection } from "./accounts-sections/net-worth-history";

const SPARKLINE_WEEKS = 12;
const DAYS_PER_WEEK = 7;

function SummarySkeleton() {
  return <Skeleton className="h-40 w-full" />;
}

function ListSkeleton() {
  return (
    <div className="grid gap-3">
      <Skeleton className="h-24 w-full" />
      <Skeleton className="h-24 w-full" />
      <Skeleton className="h-24 w-full" />
    </div>
  );
}

function SummarySection({ timeZone }: { timeZone: string }) {
  const netWorth = useNetWorth();
  const to = todayIn(timeZone);
  const history = useNetWorthHistory({
    from: shiftDate(to, -SPARKLINE_WEEKS * DAYS_PER_WEEK),
    to,
    interval: "week",
  });
  const sparkline = history.data?.slice(-SPARKLINE_WEEKS).map((point) => point.netWorth);
  return (
    <DataBoundary
      query={netWorth}
      label="net worth"
      skeleton={<SummarySkeleton />}
      isEmpty={() => false}
      data-testid="net-worth"
    >
      {(data) => <NetWorthSummary netWorth={data} sparkline={sparkline} />}
    </DataBoundary>
  );
}

export function Component() {
  const me = useCurrentUser();
  const [showHidden, setShowHidden] = useState(false);
  const accounts = useAccounts(showHidden);
  const netWorth = useNetWorth();
  const update = useUpdateAccount();

  return (
    <article className="grid max-w-[960px] gap-10" data-testid="accounts-page">
      <PageHeader
        title={PAGES.accounts.title}
        description="Everything you’ve linked, and what it adds up to."
        className="mb-0 md:mb-0"
      />
      <SummarySection timeZone={me.timeZone} />
      <NetWorthHistorySection timeZone={me.timeZone} />
      <section aria-labelledby="accounts-title" className="grid gap-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 id="accounts-title" className="text-heading-md">
            Your accounts
          </h2>
          <label className="flex min-h-11 cursor-pointer items-center gap-3 text-body">
            <input
              type="checkbox"
              className="size-5 accent-primary"
              checked={showHidden}
              onChange={(event) => {
                setShowHidden(event.target.checked);
              }}
              data-testid="show-hidden"
            />
            Show hidden accounts
          </label>
        </div>
        <DataBoundary
          query={accounts}
          label="accounts"
          skeleton={<ListSkeleton />}
          empty={
            <EmptyState
              title="No accounts yet"
              description="Link a bank or card and its accounts show up here with their balances."
              action={
                <Button asChild>
                  <Link to={PAGES.settingsConnections.path}>Link an account</Link>
                </Button>
              }
            />
          }
          data-testid="accounts"
        >
          {(list) => (
            <AccountGroups
              accounts={list}
              totals={netWorth.data?.byType}
              onChange={(id, patch) => update.mutateAsync({ id, patch })}
            />
          )}
        </DataBoundary>
      </section>
    </article>
  );
}
