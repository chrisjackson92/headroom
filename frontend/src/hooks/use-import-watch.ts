/**
 * The connections query plus a bounded watch on a freshly linked or reconnected connection
 * ("Importing transactions…", BLU-004 §4.3).
 *
 * **Design decisions:**
 * - Polling is bounded: every 5 seconds for at most 2 minutes, then it stops and says so. A
 *   page left open never polls forever.
 * - "Done" means the connection's `lastSyncedAt` is set and differs from what it was when the
 *   watch began (a reconnect keeps its old timestamp until the new sync finishes).
 * - The hook owns the query so the poll interval and the completion check read the same data.
 *
 * Used by: Settings › Linked accounts.
 *
 * @example
 * ```tsx
 * const { query, importingId, begin } = useWatchedConnections({ onDone, onTimeout });
 * begin(connectionId); // after Link succeeded
 * ```
 */
import type { UseQueryResult } from "@tanstack/react-query";
import { useEffect, useEffectEvent, useRef, useState } from "react";

import { useConnections } from "@/hooks/api/use-connections";
import type { ConnectionDto } from "@/lib/api/types";

export const IMPORT_POLL_MS = 5000;
export const IMPORT_MAX_MS = 120_000;

interface Watch {
  connectionId: string;
  /** `lastSyncedAt` when the watch began. */
  baseline: string | null;
}

/** True once the watched connection has a sync newer than the baseline. */
export function isImportDone(watch: Watch, connections: readonly ConnectionDto[]): boolean {
  const found = connections.find((c) => c.id === watch.connectionId);
  return (
    found !== undefined && found.lastSyncedAt !== null && found.lastSyncedAt !== watch.baseline
  );
}

interface Options {
  onDone: (connection: ConnectionDto) => void;
  onTimeout: () => void;
}

export interface WatchedConnections {
  query: UseQueryResult<ConnectionDto[]>;
  /** The connection being imported, or `null`. */
  importingId: string | null;
  begin: (connectionId: string) => void;
}

export function useWatchedConnections({ onDone, onTimeout }: Options): WatchedConnections {
  const [watch, setWatch] = useState<Watch | null>(null);
  const notified = useRef<Watch | null>(null);
  // Polling stops by itself the moment the sync lands: "done" is derived from the data.
  const query = useConnections({
    refetchIntervalMs: (data) =>
      watch !== null && !(data !== undefined && isImportDone(watch, data)) ? IMPORT_POLL_MS : false,
  });
  const finished =
    watch !== null && query.data !== undefined && isImportDone(watch, query.data)
      ? query.data.find((c) => c.id === watch.connectionId)
      : undefined;
  const importing = watch !== null && finished === undefined;

  const notifyDone = useEffectEvent((connection: ConnectionDto) => {
    onDone(connection);
  });
  const notifyTimeout = useEffectEvent(() => {
    if (importing) onTimeout();
    setWatch(null);
  });

  useEffect(() => {
    if (watch === null) return undefined;
    const timer = window.setTimeout(() => {
      notifyTimeout();
    }, IMPORT_MAX_MS);
    return () => {
      window.clearTimeout(timer);
    };
  }, [watch]);

  useEffect(() => {
    if (finished === undefined || notified.current === watch) return;
    notified.current = watch;
    notifyDone(finished);
  }, [finished, watch]);

  const begin = (connectionId: string) => {
    const baseline = query.data?.find((c) => c.id === connectionId)?.lastSyncedAt ?? null;
    setWatch({ connectionId, baseline });
  };

  return { query, importingId: importing ? watch.connectionId : null, begin };
}
