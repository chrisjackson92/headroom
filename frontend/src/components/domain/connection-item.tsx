/**
 * One linked account (a connection) in Settings › Linked accounts: status, last synced, its
 * accounts, and the actions that fit its state (CON-002 §3, BLU-006 §5, §6, T-044).
 *
 * **Design decisions:**
 * - Status is icon + words, never colour alone (BLU-004 §7.2). The server's `statusMessage` is
 *   already user-safe (CON-002), so it is shown as written.
 * - Actions follow the state: active → Sync now; needs reconnecting → one "Reconnect" (Plaid
 *   update mode); always → Disconnect, which confirms first. `disconnected` has no actions.
 * - Stale data is said plainly with its date, not hidden (BLU-006 §6, "Your data is from Dec 8").
 * - Sandbox connections are labelled "Sandbox" so test data is never mistaken for real money.
 *
 * Used by: Settings › Linked accounts.
 *
 * @example
 * ```tsx
 * <ConnectionItem connection={connection} timeZone={me.timeZone} />
 * ```
 * Story: `components/domain/connection-item.stories.tsx`.
 */
import { Badge } from "@/components/ui/badge";
import type { ConnectionDto } from "@/lib/api/types";
import { CONNECTION_STATUS, isStale } from "@/lib/connections";
import { formatInstant } from "@/lib/dates";

import { DisconnectDialog } from "./disconnect-dialog";
import { type LinkedEvent, PlaidLinkButton } from "./plaid-link-button";
import { SyncButton } from "./sync-button";

interface ConnectionItemProps {
  connection: ConnectionDto;
  /** The user's IANA time zone, for "Last synced". */
  timeZone: string;
  /** Open Plaid update mode straight away (arrived from the top bar's "Reconnect"). */
  autoReconnect?: boolean | undefined;
  onLinked?: ((event: LinkedEvent) => void) | undefined;
  "data-testid"?: string;
}

function lastSyncedText(connection: ConnectionDto, timeZone: string): string {
  if (connection.lastSyncedAt === null) return "Not synced yet";
  const when = formatInstant(connection.lastSyncedAt, timeZone);
  return isStale(connection.lastSyncedAt, Date.now())
    ? `Your data is from ${when}`
    : `Last synced ${when}`;
}

function Actions({ connection, autoReconnect, onLinked }: Omit<ConnectionItemProps, "timeZone">) {
  const { id, institutionName, environment, status } = connection;
  return (
    <div className="flex flex-wrap items-start gap-2">
      {status === "active" && <SyncButton connectionId={id} institutionName={institutionName} />}
      {(status === "reauthRequired" || status === "error") && (
        <PlaidLinkButton
          environment={environment}
          connectionId={id}
          autoLaunch={autoReconnect === true}
          onLinked={onLinked}
          data-testid={`connection-reconnect-${id}`}
        >
          Reconnect<span className="sr-only"> {institutionName}</span>
        </PlaidLinkButton>
      )}
      {status !== "disconnected" && (
        <DisconnectDialog connectionId={id} institutionName={institutionName} />
      )}
    </div>
  );
}

export function ConnectionItem({
  connection,
  timeZone,
  autoReconnect,
  onLinked,
  "data-testid": testId = "connection-item",
}: ConnectionItemProps) {
  const visual = CONNECTION_STATUS[connection.status];
  return (
    <li className="grid gap-3 rounded-lg border p-4" data-testid={`${testId}-${connection.id}`}>
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <h3 className="text-heading-md text-text-primary">{connection.institutionName}</h3>
        {connection.environment === "sandbox" && <Badge variant="outline">Sandbox</Badge>}
        <p className="flex items-center gap-1 text-small" data-testid={`${testId}-status`}>
          <visual.Icon aria-hidden="true" className={`size-4 ${visual.tone}`} />
          {visual.label}
        </p>
      </div>
      <p className="text-small text-text-secondary">{lastSyncedText(connection, timeZone)}</p>
      {connection.statusMessage !== null && (
        <p className="text-small text-text-primary" data-testid={`${testId}-message`}>
          {connection.statusMessage}
        </p>
      )}
      <ul
        aria-label={`Accounts at ${connection.institutionName}`}
        className="grid gap-1 text-small"
      >
        {connection.accounts.map((account) => (
          <li key={account.id}>
            {account.name}
            {account.mask !== null && (
              <span className="text-text-secondary"> ending {account.mask}</span>
            )}
          </li>
        ))}
      </ul>
      <Actions connection={connection} autoReconnect={autoReconnect} onLinked={onLinked} />
    </li>
  );
}
