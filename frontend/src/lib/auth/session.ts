/**
 * Session transitions on the client: what the cache looks like when a session starts or ends
 * (BLU-004 §4.1).
 *
 * SECURITY-CRITICAL: requires independent review (previous user's data must never survive).
 *
 * Design decisions:
 * - The signed-in user lives ONLY in the TanStack Query cache under `qk.auth.me()` (`MeDto` or
 *   `null` for anonymous). Nothing about the session is written to storage (BLU-004 §4.1 step 3).
 * - Ending a session removes EVERY cached query except the session's own key, so the next user
 *   in this tab can never see the previous user's data (T-027 acceptance), then sets `me` to
 *   `null` so guards react at once without a refetch.
 * - Starting a session also refreshes the antiforgery cookie: ASP.NET Core ties the token to the
 *   identity, so a token fetched while anonymous is not valid after sign-in (CON-001 §2.2).
 *
 * @example
 * ```ts
 * startSession(queryClient, result.user);
 * endSession(queryClient);
 * ```
 */
import type { QueryClient } from "@tanstack/react-query";

import { api } from "@/lib/api/client";
import { qk } from "@/lib/api/query-keys";
import type { MeDto } from "@/lib/api/types";

const SESSION_ROOT: string = qk.auth.all[0];

/** `GET /api/auth/csrf`: sets the readable `XSRF-TOKEN` cookie (CON-001 §2.2). Never throws. */
export async function refreshCsrf(signal?: AbortSignal): Promise<void> {
  try {
    await api.GET("/api/auth/csrf", signal === undefined ? {} : { signal });
  } catch {
    // Network failure: the next unsafe request fails with a clear error instead.
  }
}

/** Removes all cached data of the previous session, keeping only the session key itself. */
export function endSession(queryClient: QueryClient): void {
  const isUserData = (query: { queryKey: readonly unknown[] }) =>
    query.queryKey[0] !== SESSION_ROOT;
  void queryClient.cancelQueries({ predicate: isUserData });
  queryClient.removeQueries({ predicate: isUserData });
  queryClient.setQueryData(qk.auth.me(), null);
}

/** Records the signed-in user and renews the antiforgery token. */
export async function startSession(queryClient: QueryClient, me: MeDto): Promise<void> {
  await refreshCsrf();
  queryClient.setQueryData(qk.auth.me(), me);
}
