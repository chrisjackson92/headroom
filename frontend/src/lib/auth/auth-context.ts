/**
 * The auth context shared by `AuthProvider`, the route guards and the pages (BLU-004 §4).
 *
 * SECURITY-CRITICAL: requires independent review.
 *
 * `me` is the signed-in user or `null` for an anonymous visitor. `sessionNotice` says why the
 * last session ended, so the sign-in page can explain it (BLU-006 §5: say what happened).
 */
import { createContext } from "react";

import type { MeDto } from "@/lib/api/types";

/** Why a session ended. The value is also the `?notice=` code on the sign-in page. */
export type SessionNotice =
  "session-ended" | "idle" | "signed-out" | "revoked-all" | "account-deleted";

/** Notices set by the sign-in page's own `?notice=` query (adds the password-reset success). */
export type LoginNotice = SessionNotice | "password-reset";

export interface AuthContextValue {
  me: MeDto | null;
  /** Set when a signed-in session ended; `null` otherwise. Cleared by the next sign-in. */
  sessionNotice: SessionNotice | null;
  /** Ends the client session (cache cleared, `me` = null) and records why. */
  endSessionWith: (notice: SessionNotice) => void;
  /** Asks the server to end the session, then ends it here. Never rejects. */
  signOut: () => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

const LOGIN_NOTICES: readonly string[] = [
  "session-ended",
  "idle",
  "signed-out",
  "revoked-all",
  "account-deleted",
  "password-reset",
];

function isLoginNotice(value: string): value is LoginNotice {
  return LOGIN_NOTICES.includes(value);
}

/** Narrows an untrusted `?notice=` value to a known code. */
export function parseLoginNotice(value: string | null): LoginNotice | null {
  return value !== null && isLoginNotice(value) ? value : null;
}
