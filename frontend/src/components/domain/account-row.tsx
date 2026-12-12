/**
 * One account in the Accounts list: name, where it is from, its balance, and its settings
 * (CON-002 §4 `AccountDto`, BLU-004 §6.1, T-046).
 *
 * **Design decisions:**
 * - The balance is shown, never derived. A liability's balance is the amount owed, so it says
 *   "owed" in words instead of relying on a sign or colour (BLU-006 §4).
 * - Switches are native checkboxes in a labelled group: "Counts toward net worth", "Counts in
 *   budgets", "Hidden". Each says what it changes in plain words.
 * - Quiet facts that change what the user sees (hidden, left out of net worth, closed) are
 *   written out as badges with words.
 * - `onChange` returns a promise so the caller owns the mutation; a failed toggle is reported
 *   here under the row and the checkbox reflects the server again (the cache rolls back).
 *
 * Used by: `AccountGroups` on the Accounts page.
 *
 * @example
 * ```tsx
 * <AccountRow account={account} onChange={(patch) => update.mutateAsync({ id: account.id, patch })} />
 * ```
 * Story: `components/domain/account-row.stories.tsx`.
 */
import { useId, useState } from "react";

import { Badge } from "@/components/ui/badge";
import { actionErrorMessage } from "@/lib/api/error-messages";
import type { AccountDto, UpdateAccountRequest } from "@/lib/api/types";

import { MoneyText } from "./money-text";
import { RenameAccountDialog } from "./rename-account-dialog";

interface AccountRowProps {
  account: AccountDto;
  /** Applies a change; rejects with the API error when refused. */
  onChange: (patch: UpdateAccountRequest) => Promise<unknown>;
  "data-testid"?: string;
}

const SETTINGS = [
  { field: "includeInNetWorth", label: "Counts toward net worth" },
  { field: "includeInBudget", label: "Counts in budgets" },
  { field: "isHidden", label: "Hidden from lists" },
] as const satisfies readonly { field: keyof UpdateAccountRequest; label: string }[];

function subtitle(account: AccountDto): string {
  return [
    account.institutionName,
    account.subtype,
    account.mask === null ? null : `ending ${account.mask}`,
  ]
    .filter((part): part is string => part !== null && part !== "")
    .join(" · ");
}

function Balance({ account }: { account: AccountDto }) {
  if (account.currentBalance === null) {
    return <p className="text-text-secondary">Balance unavailable</p>;
  }
  return (
    <p className="text-heading-md text-text-primary">
      <MoneyText
        amount={account.currentBalance}
        sign="never"
        data-testid={`${account.id}-balance`}
      />
      {account.classification === "liability" && (
        <span className="ml-1 text-body font-normal text-text-secondary">owed</span>
      )}
    </p>
  );
}

function Facts({ account }: { account: AccountDto }) {
  return (
    <div className="flex flex-wrap gap-2">
      {account.isHidden && <Badge variant="outline">Hidden</Badge>}
      {!account.includeInNetWorth && <Badge variant="outline">Not in net worth</Badge>}
      {!account.includeInBudget && <Badge variant="outline">Not in budgets</Badge>}
      {account.closedAt !== null && <Badge variant="outline">Closed</Badge>}
    </div>
  );
}

export function AccountRow({
  account,
  onChange,
  "data-testid": testId = `account-${account.id}`,
}: AccountRowProps) {
  const groupId = useId();
  const [error, setError] = useState<string | null>(null);

  const apply = async (patch: UpdateAccountRequest) => {
    setError(null);
    try {
      await onChange(patch);
    } catch (cause) {
      setError(actionErrorMessage(cause));
    }
  };

  return (
    <li className="grid gap-3 rounded-lg border p-4" data-testid={testId}>
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <h4 className="truncate text-body font-medium text-text-primary">{account.name}</h4>
          <p className="truncate text-small text-text-secondary">{subtitle(account)}</p>
        </div>
        <Balance account={account} />
      </div>
      <Facts account={account} />
      <details className="text-small">
        <summary className="min-h-11 cursor-pointer py-2 text-text-primary">
          Manage<span className="sr-only"> {account.name}</span>
        </summary>
        <div className="grid gap-4 pb-2">
          <fieldset className="grid gap-1">
            <legend className="sr-only">Settings for {account.name}</legend>
            {SETTINGS.map(({ field, label }) => (
              <label
                key={field}
                className="flex min-h-11 cursor-pointer items-center gap-3"
                htmlFor={`${groupId}-${field}`}
              >
                <input
                  type="checkbox"
                  id={`${groupId}-${field}`}
                  className="size-5 accent-primary"
                  checked={account[field]}
                  onChange={(event) => {
                    void apply({ [field]: event.target.checked });
                  }}
                  data-testid={`${testId}-${field}`}
                />
                {label}
              </label>
            ))}
          </fieldset>
          <div>
            <RenameAccountDialog
              accountName={account.name}
              onRename={(name) => onChange({ name })}
              data-testid={`${testId}-rename`}
            />
          </div>
        </div>
      </details>
      {error !== null && (
        <p role="alert" className="text-small text-destructive" data-testid={`${testId}-error`}>
          {error}
        </p>
      )}
    </li>
  );
}
