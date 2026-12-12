/**
 * Query and mutation hooks for CON-002 §4 (Accounts and net worth). One file per CON-002 group.
 *
 * Design decisions:
 * - Every total comes from `/net-worth` and `/net-worth/history`; nothing is summed here
 *   (CON-001 §8).
 * - `useUpdateAccount` is optimistic only for fields that change no number: the name and
 *   `isHidden`. Including or excluding an account changes net worth and budgets, so those wait
 *   for the server and then refetch the money views (BLU-004 §3.3).
 * - History requests always carry explicit `from`, `to` and `interval`, even though the server
 *   has defaults, so the cache key and the request say the same thing.
 *
 * @example
 * ```tsx
 * const accounts = useAccounts();
 * const update = useUpdateAccount();
 * update.mutate({ id, patch: { name: "Rainy day" } });
 * ```
 */
import {
  keepPreviousData,
  type QueryClient,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";

import { api } from "@/lib/api/client";
import { unwrap } from "@/lib/api/problem";
import { qk } from "@/lib/api/query-keys";
import type { AccountDto, NetWorthInterval, UpdateAccountRequest } from "@/lib/api/types";

/** `GET /api/accounts`. Hidden accounts only when asked for. */
export function useAccounts(includeHidden = false) {
  return useQuery({
    queryKey: qk.accounts.list(includeHidden),
    queryFn: async ({ signal }) =>
      unwrap(await api.GET("/api/accounts", { params: { query: { includeHidden } }, signal })),
  });
}

/** `GET /api/net-worth`. */
export function useNetWorth() {
  return useQuery({
    queryKey: qk.netWorth.current(),
    queryFn: async ({ signal }) => unwrap(await api.GET("/api/net-worth", { signal })),
  });
}

interface HistoryRange {
  /** First date, inclusive (`YYYY-MM-DD`). */
  from: string;
  /** Last date, inclusive (`YYYY-MM-DD`). */
  to: string;
  interval: NonNullable<NetWorthInterval>;
}

/** `GET /api/net-worth/history` (at most five years). */
export function useNetWorthHistory({ from, to, interval }: HistoryRange) {
  return useQuery({
    queryKey: qk.netWorth.history(from, to, interval),
    // Keep the old chart on screen while a new range loads, so the filters do not flicker away.
    placeholderData: keepPreviousData,
    queryFn: async ({ signal }) =>
      unwrap(
        await api.GET("/api/net-worth/history", {
          params: { query: { from, to, interval } },
          signal,
        }),
      ),
  });
}

interface UpdateAccountInput {
  id: string;
  patch: UpdateAccountRequest;
}

/** Fields whose change moves no money figure, so the UI may show them before the server agrees. */
function isCosmetic(patch: UpdateAccountRequest): boolean {
  return patch.includeInNetWorth === undefined && patch.includeInBudget === undefined;
}

function patchCachedAccounts(
  queryClient: QueryClient,
  { id, patch }: UpdateAccountInput,
): [readonly unknown[], AccountDto[] | undefined][] {
  const previous = queryClient.getQueriesData<AccountDto[]>({ queryKey: qk.accounts.all });
  queryClient.setQueriesData<AccountDto[]>({ queryKey: qk.accounts.all }, (accounts) =>
    accounts?.map((account) => (account.id === id ? { ...account, ...patch } : account)),
  );
  return previous;
}

/** `PATCH /api/accounts/{id}`: name, includeInNetWorth, includeInBudget, isHidden. */
export function useUpdateAccount() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, patch }: UpdateAccountInput) =>
      unwrap(await api.PATCH("/api/accounts/{id}", { params: { path: { id } }, body: patch })),
    onMutate: async (input) => {
      if (!isCosmetic(input.patch)) return { previous: [] };
      await queryClient.cancelQueries({ queryKey: qk.accounts.all });
      return { previous: patchCachedAccounts(queryClient, input) };
    },
    onError: (_error, _input, context) => {
      for (const [key, data] of context?.previous ?? []) queryClient.setQueryData(key, data);
    },
    onSettled: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: qk.accounts.all }),
        queryClient.invalidateQueries({ queryKey: qk.netWorth.all }),
        queryClient.invalidateQueries({ queryKey: qk.dashboard.all }),
      ]);
    },
  });
}
