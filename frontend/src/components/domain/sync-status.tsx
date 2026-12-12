/**
 * Sync indicator in the top bar (BLU-006 §8, T-045): last synced, syncing, or needs reconnecting.
 *
 * **Design decisions:**
 * - `SyncStatusView` is pure (a `SyncSummary` in, markup out); `SyncStatus` feeds it from the
 *   connections list and the "a sync is running" mutation state.
 * - The wrapper is a polite live region that is always mounted, so a change from "Syncing…" to
 *   "Synced Dec 10, 3:04 PM" or to "Reconnect X" is announced without stealing focus.
 * - State is icon plus text, never colour alone. Stale data and reconnect tint the icon only (warning text fails contrast); text stays primary ink.
 * - "Reconnect" is a link to `/settings/connections?reconnect=<id>`, which opens Link in update
 *   mode there. The Plaid script therefore never loads outside the connections page.
 * - Quiet while loading, on error, or with no connections (the Accounts page owns that empty state).
 *
 * Used by: `TopBar`.
 *
 * @example
 * ```tsx
 * <SyncStatusView summary={{ kind: "synced", text: "Synced Dec 10, 3:04 PM" }} />
 * ```
 */
import { useIsMutating } from "@tanstack/react-query";
import { AlertTriangle, CircleCheck, Clock, RefreshCw } from "lucide-react";
import { Link } from "react-router";

import { SYNC_MUTATION_KEY, useConnections } from "@/hooks/api/use-connections";
import { useAuth } from "@/hooks/use-auth";
import { summarizeSync, type SyncSummary } from "@/lib/connections";

function Body({ summary }: { summary: SyncSummary }) {
  switch (summary.kind) {
    case "none":
      return null;
    case "syncing":
      return (
        <span className="flex min-w-0 max-w-full items-center gap-1.5 text-text-secondary">
          <RefreshCw aria-hidden="true" className="size-4 shrink-0 motion-safe:animate-spin" />
          <span className="min-w-0 truncate">{summary.text}</span>
        </span>
      );
    case "reconnect":
      return (
        <Link
          to={`/settings/connections?reconnect=${encodeURIComponent(summary.connectionId)}`}
          className="flex min-h-11 min-w-0 max-w-full items-center gap-1.5 rounded-md px-2 text-text-primary underline"
          data-testid="sync-status-reconnect"
        >
          <AlertTriangle aria-hidden="true" className="size-4 shrink-0 text-status-warning" />
          <span className="min-w-0 truncate">{summary.text}</span>
        </Link>
      );
    case "stale":
      return (
        <span className="flex min-w-0 max-w-full items-center gap-1.5 text-text-primary">
          <Clock aria-hidden="true" className="size-4 shrink-0 text-status-warning" />
          <span className="min-w-0 truncate">{summary.text}</span>
        </span>
      );
    case "synced":
      return (
        <span className="flex min-w-0 max-w-full items-center gap-1.5 text-text-secondary">
          <CircleCheck aria-hidden="true" className="size-4 shrink-0" />
          <span className="min-w-0 truncate">{summary.text}</span>
        </span>
      );
  }
}

export function SyncStatusView({ summary }: { summary: SyncSummary }) {
  return (
    <div
      role="status"
      aria-live="polite"
      className="min-w-0 text-body-sm"
      data-testid="sync-status"
      data-kind={summary.kind}
    >
      <Body summary={summary} />
    </div>
  );
}

export function SyncStatus() {
  const { me } = useAuth();
  const connections = useConnections();
  const running = useIsMutating({ mutationKey: SYNC_MUTATION_KEY }) > 0;
  if (!me || !connections.data) return null;
  const summary = summarizeSync({
    connections: connections.data,
    isSyncing: running,
    nowMs: connections.dataUpdatedAt, // time of the fetch; refetch on focus keeps it current
    timeZone: me.timeZone,
  });
  return <SyncStatusView summary={summary} />;
}
