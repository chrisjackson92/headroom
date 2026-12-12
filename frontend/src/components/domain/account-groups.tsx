/**
 * Accounts grouped by type, each group headed by its total (CON-002 §4, BLU-004 §6.1, T-046).
 *
 * **Design decisions:**
 * - Grouping and ordering are presentation; the group totals are `NetWorthDto.byType` from the
 *   server, matched by account type. Nothing is added up here (CON-001 §8). A group with no
 *   included accounts has no server total, so it shows its heading only.
 * - Groups with no accounts are not shown (a heading over nothing is noise).
 * - Type order is fixed (cash, investments, credit, loans, other) so a list never reshuffles.
 *
 * Used by: the Accounts page.
 *
 * @example
 * ```tsx
 * <AccountGroups accounts={accounts} totals={netWorth.byType} onChange={(id, patch) => update(id, patch)} />
 * ```
 * Story: `components/domain/account-groups.stories.tsx`.
 */
import type { AccountDto, AccountType, NetWorthDto, UpdateAccountRequest } from "@/lib/api/types";

import { AccountRow } from "./account-row";
import { MoneyText } from "./money-text";

const GROUPS = [
  { type: "depository", title: "Cash and bank accounts" },
  { type: "investment", title: "Investments" },
  { type: "credit", title: "Credit cards" },
  { type: "loan", title: "Loans" },
  { type: "other", title: "Other accounts" },
] as const satisfies readonly { type: AccountType; title: string }[];

interface AccountGroupsProps {
  accounts: readonly AccountDto[];
  /** `NetWorthDto.byType`; `undefined` while it loads or if it failed. */
  totals: NetWorthDto["byType"] | undefined;
  onChange: (id: string, patch: UpdateAccountRequest) => Promise<unknown>;
}

function GroupTotal({
  total,
  type,
}: {
  total: NetWorthDto["byType"][number] | undefined;
  type: AccountType;
}) {
  if (total === undefined) return null;
  return (
    <p className="text-body text-text-secondary" data-testid={`group-total-${type}`}>
      <MoneyText amount={total.total} sign="never" />
      {total.classification === "liability" && " owed"}
    </p>
  );
}

export function AccountGroups({ accounts, totals, onChange }: AccountGroupsProps) {
  return (
    <div className="grid gap-8" data-testid="account-groups">
      {GROUPS.map(({ type, title }) => {
        const inGroup = accounts.filter((account) => account.type === type);
        if (inGroup.length === 0) return null;
        const headingId = `group-${type}`;
        return (
          <section key={type} aria-labelledby={headingId} className="grid gap-3">
            <div className="flex flex-wrap items-baseline justify-between gap-2">
              <h3 id={headingId} className="text-heading-md text-text-primary">
                {title}
              </h3>
              <GroupTotal total={totals?.find((entry) => entry.type === type)} type={type} />
            </div>
            <ul className="grid gap-3" aria-labelledby={headingId}>
              {inGroup.map((account) => (
                <AccountRow
                  key={account.id}
                  account={account}
                  onChange={(patch) => onChange(account.id, patch)}
                />
              ))}
            </ul>
          </section>
        );
      })}
    </div>
  );
}
