/**
 * Reads the auth context. Must be used inside `AuthProvider`.
 *
 * - `useAuth()`        — `me` may be `null` (public pages).
 * - `useCurrentUser()` — for pages under `RequireAuth`, where `me` is always set.
 *
 * @example
 * ```tsx
 * const { me, signOut } = useAuth();
 * const user = useCurrentUser();
 * ```
 */
import { useContext } from "react";

import type { MeDto } from "@/lib/api/types";
import { AuthContext, type AuthContextValue } from "@/lib/auth/auth-context";

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext);
  if (value === null) throw new Error("useAuth must be used inside <AuthProvider>.");
  return value;
}

export function useCurrentUser(): MeDto {
  const { me } = useAuth();
  if (me === null) throw new Error("useCurrentUser must be used under RequireAuth.");
  return me;
}
