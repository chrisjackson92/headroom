/**
 * Query and mutation hooks for CON-002 §3 (Connections). One file per CON-002 group.
 *
 * SECURITY-CRITICAL: requires independent review (Plaid link token and public token handling).
 *
 * Design decisions:
 * - The link token and the one-time public token are secrets in transit. They exist only in
 *   mutation variables or results in memory (`gcTime: 0`, so the cache drops them as soon as the
 *   mutation has no observers), and are never logged, put in a URL, a query key or storage.
 *   Callers call `reset()` once the Link session ends.
 * - `exchange` carries an `Idempotency-Key` created ONCE per Link session by the caller
 *   (`crypto.randomUUID()`), so a retried exchange cannot link an institution twice
 *   (CON-001 §8, BLU-004 §4.3).
 * - Anything that changes the set of accounts or balances invalidates the money views
 *   (BLU-004 §3.3): connections, accounts, net worth and the dashboard.
 * - `useConnections` can poll while a first import is running ("Importing transactions…",
 *   BLU-004 §4.3); polling is the caller's choice and always bounded.
 *
 * @example
 * ```tsx
 * const connections = useConnections({ refetchIntervalMs: importing ? 5000 : false });
 * const linkToken = useLinkToken();
 * ```
 */
import { type QueryClient, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";

import { api } from "@/lib/api/client";
import { unwrap } from "@/lib/api/problem";
import { qk } from "@/lib/api/query-keys";
import type { ConnectionDto, DisconnectMode, ProviderEnvironment } from "@/lib/api/types";

/** Refetch everything a changed connection can affect. */
async function invalidateMoneyViews(queryClient: QueryClient): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: qk.connections.all }),
    queryClient.invalidateQueries({ queryKey: qk.accounts.all }),
    queryClient.invalidateQueries({ queryKey: qk.netWorth.all }),
    queryClient.invalidateQueries({ queryKey: qk.dashboard.all }),
  ]);
}

interface UseConnectionsOptions {
  /** Poll interval in ms, `false` for none, or a function of the latest data. */
  refetchIntervalMs?: number | false | ((data: ConnectionDto[] | undefined) => number | false);
}

/** `GET /api/connections`. */
export function useConnections({ refetchIntervalMs = false }: UseConnectionsOptions = {}) {
  return useQuery({
    queryKey: qk.connections.list(),
    queryFn: async ({ signal }) => unwrap(await api.GET("/api/connections", { signal })),
    refetchInterval:
      typeof refetchIntervalMs === "function"
        ? (query) => refetchIntervalMs(query.state.data)
        : refetchIntervalMs,
  });
}

interface LinkTokenInput {
  environment: ProviderEnvironment;
  /** Present for Link update mode (re-authentication of that connection). */
  connectionId?: string;
}

/** `POST /api/connections/link-token`: a short-lived Link token. Memory only. */
export function useLinkToken() {
  return useMutation({
    mutationFn: async ({ environment, connectionId }: LinkTokenInput) =>
      unwrap(
        await api.POST("/api/connections/link-token", {
          body: {
            provider: "plaid",
            environment,
            ...(connectionId === undefined ? {} : { connectionId }),
          },
        }),
      ),
    gcTime: 0,
  });
}

interface ExchangeInput {
  environment: ProviderEnvironment;
  /** One-time token from Link `onSuccess`. Never stored or logged. */
  publicToken: string;
  institutionId: string;
  institutionName: string;
  /** Created once per Link session, so a retry is a replay, not a second link. */
  idempotencyKey: string;
}

/** `POST /api/connections/exchange`: 201 `ConnectionDto`; 409 `duplicate_connection`. */
export function useExchangeConnection() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ idempotencyKey, ...body }: ExchangeInput) =>
      unwrap(
        await api.POST("/api/connections/exchange", {
          params: { header: { "Idempotency-Key": idempotencyKey } },
          body: { provider: "plaid", ...body },
        }),
      ),
    gcTime: 0,
    onSuccess: () => invalidateMoneyViews(queryClient),
  });
}

/** `POST /api/connections/{id}/reconnected`: after Link update mode succeeded. */
export function useReconnected() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (id: string) => {
      unwrap(await api.POST("/api/connections/{id}/reconnected", { params: { path: { id } } }));
    },
    onSuccess: () => invalidateMoneyViews(queryClient),
  });
}

/** Mutation key of a sync, so the top bar can tell that one is running (`useIsMutating`). */
export const SYNC_MUTATION_KEY = ["connections", "sync"] as const;

/** `POST /api/connections/{id}/sync`: 202; 409 `connection_reauth_required`; 429 (6 per hour). */
export function useSyncConnection() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationKey: SYNC_MUTATION_KEY,
    mutationFn: async (id: string) =>
      unwrap(await api.POST("/api/connections/{id}/sync", { params: { path: { id } } })),
    onSettled: () => queryClient.invalidateQueries({ queryKey: qk.connections.all }),
  });
}

interface DisconnectInput {
  id: string;
  mode: DisconnectMode;
}

/** `DELETE /api/connections/{id}?mode=`: `keepHistory` (default) or `deleteData`. */
export function useDisconnect() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, mode }: DisconnectInput) => {
      unwrap(
        await api.DELETE("/api/connections/{id}", { params: { path: { id }, query: { mode } } }),
      );
    },
    onSuccess: () => invalidateMoneyViews(queryClient),
  });
}
