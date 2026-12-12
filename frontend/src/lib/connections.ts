/**
 * How a connection's state is presented: words, icon and tone (BLU-004 §7.2, BLU-006 §5, §6).
 *
 * Design decisions:
 * - Status colours are reserved for state and ALWAYS come with an icon and a label, never colour
 *   alone. The words follow the glossary: a connection is a "linked account" in the UI.
 * - "Needs reauth" is a recoverable state with one clear action ("Reconnect"), phrased without
 *   blame (BLU-006 §5 "Sync error").
 * - "Stale" (BLU-006 §6): data older than 24 hours is called out even when the status is active.
 *
 * Used by: `ConnectionItem`, `SyncStatus` in the top bar, the accounts page banner.
 *
 * @example
 * ```ts
 * CONNECTION_STATUS.reauthRequired.label; // "Needs reconnecting"
 * isStale("2026-12-08T10:00:00Z", Date.parse("2026-12-10T10:00:00Z")); // true
 * ```
 */
import { AlertTriangle, CircleCheck, OctagonX, Unplug } from "lucide-react";

import type { ConnectionDto, ConnectionStatus } from "@/lib/api/types";

export const CONNECTION_STATUS = {
  active: { label: "Connected", Icon: CircleCheck, tone: "text-status-good" },
  reauthRequired: { label: "Needs reconnecting", Icon: AlertTriangle, tone: "text-status-warning" },
  error: { label: "Problem syncing", Icon: OctagonX, tone: "text-status-critical" },
  disconnected: { label: "Disconnected", Icon: Unplug, tone: "text-text-secondary" },
} as const satisfies Record<ConnectionStatus, { label: string; Icon: unknown; tone: string }>;

const STALE_AFTER_MS = 24 * 60 * 60 * 1000;

/** True when a sync is older than 24 hours (BLU-006 §6 "Stale"); unknown counts as stale. */
export function isStale(lastSyncedAt: string | null, nowMs: number): boolean {
  if (lastSyncedAt === null) return true;
  const synced = Date.parse(lastSyncedAt);
  return Number.isNaN(synced) || nowMs - synced > STALE_AFTER_MS;
}

/** The connection that most needs attention: reconnect first, then errors; `null` when all fine. */
export function connectionNeedingAction(
  connections: readonly ConnectionDto[],
): ConnectionDto | null {
  return (
    connections.find((c) => c.status === "reauthRequired") ??
    connections.find((c) => c.status === "error") ??
    null
  );
}

/** Newest `lastSyncedAt` across active connections, or `null` when nothing has synced. */
export function latestSync(connections: readonly ConnectionDto[]): string | null {
  const times = connections
    .filter((c) => c.status === "active")
    .map((c) => c.lastSyncedAt)
    .filter((t): t is string => t !== null)
    .sort();
  return times.at(-1) ?? null;
}
