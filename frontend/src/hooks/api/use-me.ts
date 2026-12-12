/**
 * Query and mutation hooks for CON-002 §2 (Profile and security). One file per CON-002 group.
 *
 * SECURITY-CRITICAL: requires independent review (MFA secrets, recovery codes, sessions).
 *
 * Design decisions:
 * - The MFA shared key and recovery codes are returned by mutations and handed straight to the
 *   caller. They are never put in the query cache (`useMutation` data is cleared with `reset()`),
 *   never logged and never stored (T-032). Callers call `reset()` when their dialog closes.
 * - Changing MFA state or the password changes the server's security stamp, so the affected
 *   queries are invalidated here (BLU-004 §3.3).
 * - The profile update is optimistic: the name is not a money figure (BLU-004 §3.3 permits it),
 *   and it rolls back on failure.
 *
 * @example
 * ```tsx
 * const mfa = useMfaStatus();
 * const setup = useMfaSetup();
 * ```
 */
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";

import { api } from "@/lib/api/client";
import { unwrap } from "@/lib/api/problem";
import { qk } from "@/lib/api/query-keys";
import type { MeDto, UpdateMeRequest } from "@/lib/api/types";

/** `PATCH /api/me` with an optimistic cache update and rollback. */
export function useUpdateProfile() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: UpdateMeRequest) => unwrap(await api.PATCH("/api/me", { body })),
    onMutate: async (body) => {
      await queryClient.cancelQueries({ queryKey: qk.auth.me() });
      const previous = queryClient.getQueryData<MeDto | null>(qk.auth.me());
      if (previous) queryClient.setQueryData(qk.auth.me(), { ...previous, ...body });
      return { previous };
    },
    onError: (_error, _body, context) => {
      if (context?.previous) queryClient.setQueryData(qk.auth.me(), context.previous);
    },
    onSuccess: (me) => {
      queryClient.setQueryData(qk.auth.me(), me);
    },
  });
}

/** `POST /api/me/change-password`: 204 (other sessions revoked); 401 wrong current password. */
export function useChangePassword() {
  return useMutation({
    mutationFn: async (body: { currentPassword: string; newPassword: string }) => {
      unwrap(await api.POST("/api/me/change-password", { body }));
    },
  });
}

/**
 * `DELETE /api/me`: 204 (connections revoked at the providers, all data deleted, session ended).
 * 401 `invalid_credentials` = wrong password or code (does NOT end the session). Nothing is
 * invalidated or cached: the caller ends the session, which drops every query. The password and
 * code live only in the mutation variables.
 */
export function useDeleteAccount() {
  return useMutation({
    mutationFn: async (body: { password: string; code?: string }) => {
      unwrap(await api.DELETE("/api/me", { body }));
    },
    gcTime: 0,
  });
}

/** `GET /api/me/mfa`. */
export function useMfaStatus() {
  return useQuery({
    queryKey: qk.me.mfa(),
    queryFn: async ({ signal }) => unwrap(await api.GET("/api/me/mfa", { signal })),
  });
}

/** `POST /api/me/mfa/setup`: the shared key and `otpauth://` URI. Secret: keep in memory only. */
export function useMfaSetup() {
  return useMutation({
    mutationFn: async () => unwrap(await api.POST("/api/me/mfa/setup")),
    gcTime: 0,
  });
}

/** `POST /api/me/mfa/enable`: returns the recovery codes ONCE. */
export function useMfaEnable() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: { code: string }) =>
      unwrap(await api.POST("/api/me/mfa/enable", { body })),
    gcTime: 0,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: qk.me.mfa() });
      await queryClient.invalidateQueries({ queryKey: qk.auth.me() });
    },
  });
}

/** `POST /api/me/mfa/disable`: 204; 401 wrong password or code; 409 production connections exist. */
export function useMfaDisable() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: { password: string; code: string }) => {
      unwrap(await api.POST("/api/me/mfa/disable", { body }));
    },
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: qk.me.mfa() });
      await queryClient.invalidateQueries({ queryKey: qk.auth.me() });
    },
  });
}

/** `POST /api/me/mfa/recovery-codes`: new codes, shown once (the old ones stop working). */
export function useRegenerateRecoveryCodes() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: { code: string }) =>
      unwrap(await api.POST("/api/me/mfa/recovery-codes", { body })),
    gcTime: 0,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: qk.me.mfa() });
    },
  });
}

/** `POST /api/me/sessions/revoke-all`: 204; the current session ends too. */
export function useRevokeAllSessions() {
  return useMutation({
    mutationFn: async () => {
      unwrap(await api.POST("/api/me/sessions/revoke-all"));
    },
  });
}

/** `GET /api/me/security-events` with keyset "load more" (CON-001 §8). */
export function useSecurityEvents() {
  return useInfiniteQuery({
    queryKey: qk.me.securityEvents(),
    initialPageParam: undefined as string | undefined,
    queryFn: async ({ pageParam, signal }) =>
      unwrap(
        await api.GET("/api/me/security-events", {
          params: { query: pageParam === undefined ? {} : { cursor: pageParam } },
          signal,
        }),
      ),
    getNextPageParam: (last) => last.nextCursor ?? undefined,
  });
}
