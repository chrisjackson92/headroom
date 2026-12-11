/**
 * Query and mutation hooks for CON-002 §1 (Auth). One file per CON-002 group (AGT-002-FE §6).
 *
 * SECURITY-CRITICAL: requires independent review (session start and end).
 *
 * Design decisions:
 * - `useMe()` resolves to `MeDto` when signed in and to `null` when the API answers 401: an
 *   anonymous visitor is a normal state, not an error (BLU-004 §4.1 step 1, T-027).
 * - Sign-in mutations call `startSession` (cache + fresh antiforgery token); `useLogout` always
 *   ends the client session, even if the server call fails, because the user asked to leave.
 * - Pages decide where to navigate; these hooks never navigate.
 *
 * @example
 * ```tsx
 * const login = useLogin();
 * const result = await login.mutateAsync({ email, password });
 * if (result.status === "mfaRequired") navigate("/login/mfa");
 * ```
 */
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";

import { api } from "@/lib/api/client";
import { unwrap } from "@/lib/api/problem";
import { qk } from "@/lib/api/query-keys";
import type { LoginResultDto, MeDto, RegisterRequest } from "@/lib/api/types";
import { endSession, refreshCsrf, startSession } from "@/lib/auth/session";

const HTTP_UNAUTHORIZED = 401;

/** Fetches the session user; 401 means anonymous (`null`). Other failures throw `ApiError`. */
export async function fetchMe(signal?: AbortSignal): Promise<MeDto | null> {
  const result = await api.GET("/api/auth/me", signal === undefined ? {} : { signal });
  if (result.response.status === HTTP_UNAUTHORIZED) return null;
  return unwrap(result);
}

/** `GET /api/auth/me`: the signed-in user, or `null` when anonymous. */
export function useMe() {
  return useQuery({
    queryKey: qk.auth.me(),
    queryFn: ({ signal }) => fetchMe(signal),
  });
}

/** `GET /api/auth/csrf` as a once-per-page query, so the bootstrap runs it beside `me`. */
export function useCsrfBootstrap() {
  return useQuery({
    queryKey: qk.auth.csrf(),
    queryFn: async ({ signal }) => {
      await refreshCsrf(signal);
      return true;
    },
    staleTime: Infinity,
    retry: false,
  });
}

/** Completes a sign-in step: stores the user when the API says they are signed in. */
async function acceptLogin(
  queryClient: ReturnType<typeof useQueryClient>,
  result: LoginResultDto,
): Promise<LoginResultDto> {
  if (result.status === "signedIn" && result.user !== null) {
    await startSession(queryClient, result.user);
  }
  return result;
}

/** `POST /api/auth/login`. 200 `signedIn` | `mfaRequired`; 401 `invalid_credentials`; 403 `email_unconfirmed`; 429. */
export function useLogin() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: { email: string; password: string }) =>
      acceptLogin(queryClient, unwrap(await api.POST("/api/auth/login", { body }))),
  });
}

/** `POST /api/auth/login/mfa` with exactly one of `code` or `recoveryCode`. */
export function useLoginMfa() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (body: { code: string } | { recoveryCode: string }) =>
      acceptLogin(queryClient, unwrap(await api.POST("/api/auth/login/mfa", { body }))),
  });
}

/** `POST /api/auth/logout`. The client session ends whether or not the server call succeeds. */
export function useLogout() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      try {
        unwrap(await api.POST("/api/auth/logout"));
      } finally {
        endSession(queryClient);
        await refreshCsrf();
      }
    },
  });
}

/** `POST /api/auth/register`: always 202 with the same body (CON-001 §2.5). */
export function useRegister() {
  return useMutation({
    mutationFn: async (body: RegisterRequest) =>
      unwrap(await api.POST("/api/auth/register", { body })),
  });
}

/** `POST /api/auth/confirm-email`: 204, or 400 `invalid_token`. */
export function useConfirmEmail() {
  return useMutation({
    mutationFn: async (body: { userId: string; token: string }) => {
      unwrap(await api.POST("/api/auth/confirm-email", { body }));
    },
  });
}

/** `POST /api/auth/resend-confirmation`: always 202 (no enumeration). */
export function useResendConfirmation() {
  return useMutation({
    mutationFn: async (body: { email: string }) =>
      unwrap(await api.POST("/api/auth/resend-confirmation", { body })),
  });
}

/** `POST /api/auth/forgot-password`: always 202 (no enumeration). */
export function useForgotPassword() {
  return useMutation({
    mutationFn: async (body: { email: string }) =>
      unwrap(await api.POST("/api/auth/forgot-password", { body })),
  });
}

/** `POST /api/auth/reset-password`: 204, 400 `invalid_token`, or 422. */
export function useResetPassword() {
  return useMutation({
    mutationFn: async (body: { email: string; token: string; newPassword: string }) => {
      unwrap(await api.POST("/api/auth/reset-password", { body }));
    },
  });
}
