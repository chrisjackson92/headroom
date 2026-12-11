/**
 * Session bootstrap and state (BLU-004 §1.2, §4.1).
 *
 * SECURITY-CRITICAL: requires independent review (session lifecycle, cache clearing).
 *
 * **Design decisions:**
 * - Bootstrap runs `GET /api/auth/csrf` and `GET /api/auth/me` in parallel. Children render once
 *   both have settled; a failed CSRF call is not fatal (the first unsafe request then fails with
 *   a clear error), a failed `me` that is not a 401 shows a retryable error.
 * - `me` = `null` means ANONYMOUS, never "session ended". A 401 from the bootstrap `me` call
 *   changes nothing here: the `hr:unauthenticated` event it triggers is ignored unless a user
 *   was signed in. Redirecting to sign-in is the job of `RequireAuth` routes only, so a public
 *   page is never bounced (SPR-001-FE audit advisory).
 * - When the event arrives for a signed-in user, ALL cached data is dropped, `me` becomes
 *   `null`, and the reason is kept so the sign-in page can say "Your session ended."
 * - Sits above the router (it needs only the QueryClient), so guards and pages share one source.
 *
 * Used by: `app.tsx`. Related: `routes/guards.tsx`, `lib/auth/session.ts`.
 *
 * @example
 * ```tsx
 * <AuthProvider><RouterProvider router={router} /></AuthProvider>
 * ```
 */
import { useQueryClient } from "@tanstack/react-query";
import { type ReactNode, useCallback, useEffect, useMemo, useState } from "react";

import { ErrorState } from "@/components/domain/error-state";
import { FullPageSkeleton } from "@/components/layout/full-page-skeleton";
import { useCsrfBootstrap, useLogout, useMe } from "@/hooks/api/use-auth";
import { UNAUTHENTICATED_EVENT } from "@/lib/api/client";
import { qk } from "@/lib/api/query-keys";
import type { MeDto } from "@/lib/api/types";
import { AuthContext, type AuthContextValue, type SessionNotice } from "@/lib/auth/auth-context";
import { endSession } from "@/lib/auth/session";

interface AuthProviderProps {
  children: ReactNode;
}

export function AuthProvider({ children }: AuthProviderProps) {
  const queryClient = useQueryClient();
  const csrf = useCsrfBootstrap();
  const meQuery = useMe();
  const logout = useLogout();
  const me = meQuery.data ?? null;

  const [notice, setNotice] = useState<SessionNotice | null>(null);
  // A new sign-in clears the old reason (state derived during render, not in an effect).
  const [previousMe, setPreviousMe] = useState<MeDto | null>(me);
  if (me !== previousMe) {
    setPreviousMe(me);
    if (me !== null) setNotice(null);
  }

  const endSessionWith = useCallback(
    (reason: SessionNotice) => {
      setNotice(reason);
      endSession(queryClient);
    },
    [queryClient],
  );

  // 401 from any API call while signed in = the session ended. While anonymous: ignore.
  useEffect(() => {
    const onUnauthenticated = () => {
      const current = queryClient.getQueryData<MeDto | null>(qk.auth.me());
      if (current !== undefined && current !== null) endSessionWith("session-ended");
    };
    window.addEventListener(UNAUTHENTICATED_EVENT, onUnauthenticated);
    return () => {
      window.removeEventListener(UNAUTHENTICATED_EVENT, onUnauthenticated);
    };
  }, [queryClient, endSessionWith]);

  const { mutateAsync: logoutAsync } = logout;
  const signOut = useCallback(async () => {
    setNotice("signed-out");
    try {
      await logoutAsync();
    } catch {
      // The server call failed (offline, already expired): the client session ends regardless.
      endSession(queryClient);
    }
  }, [logoutAsync, queryClient]);

  const value = useMemo<AuthContextValue>(
    () => ({ me, sessionNotice: notice, endSessionWith, signOut }),
    [me, notice, endSessionWith, signOut],
  );

  if (meQuery.isPending || csrf.isPending) return <FullPageSkeleton />;
  // A failed background refresh of a known user must not throw them out of the app.
  if (meQuery.isError && meQuery.data === undefined) {
    return (
      <main className="mx-auto max-w-[720px] p-4 md:p-8" data-testid="auth-bootstrap-error">
        <ErrorState
          error={meQuery.error}
          onRetry={() => void meQuery.refetch()}
          isRetrying={meQuery.isFetching}
          data-testid="auth-bootstrap"
        />
      </main>
    );
  }
  return <AuthContext value={value}>{children}</AuthContext>;
}
