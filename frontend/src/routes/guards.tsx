/**
 * Route guards (BLU-004 §4.2).
 *
 * SECURITY-CRITICAL: requires independent review (access control and the sign-in redirect).
 *
 * **Design decisions:**
 * - The ONLY place that redirects to sign-in. Public routes never redirect on a 401, so an
 *   anonymous visitor on `/` or `/login` is left alone (T-027, SPR-001-FE audit advisory).
 * - `RequireAuth` sends an anonymous visitor to `/login?returnTo=<here>`; when a session just
 *   ended it adds a notice. A deliberate sign-out goes to plain `/login`, so the next person at
 *   the keyboard is not offered the previous user's page.
 * - After the user deletes their account the guard sends them to the landing page (`/`), not
 *   to sign-in, because there is no account to sign in to (T-048).
 * - `RequireAdmin` shows the not-found page to non-admins, never a "forbidden" page, so the
 *   existence of `/admin` is not revealed (CON-001 §3.2). The API enforces admin on its own.
 * - The first-run wizard redirect of BLU-004 §4.2 is NOT applied yet: the wizard (SPR-005) has
 *   no "skip" action, so redirecting every page there would lock a new user out of Settings.
 *
 * @example
 * ```tsx
 * { Component: RequireAuth, children: [...] }
 * ```
 */
import { Navigate, Outlet, useLocation } from "react-router";

import { useAuth } from "@/hooks/use-auth";
import { loginUrl } from "@/lib/auth/return-to";

import { NotFoundPage } from "./not-found";

/** Signed-in users only; anonymous visitors go to `/login?returnTo=…`. */
export function RequireAuth() {
  const { me, sessionNotice } = useAuth();
  const location = useLocation();
  if (me !== null) return <Outlet />;
  // The account was just deleted: go to the landing page, not the sign-in page (T-048).
  if (sessionNotice === "account-deleted") return <Navigate to="/" replace />;
  if (sessionNotice === "signed-out") {
    return <Navigate to="/login?notice=signed-out" replace />;
  }
  return <Navigate to={loginUrl(location, sessionNotice ?? undefined)} replace />;
}

/** Admins only; others see the not-found page. Render below `RequireAuth`. */
export function RequireAdmin() {
  const { me } = useAuth();
  return me?.isAdmin === true ? <Outlet /> : <NotFoundPage />;
}
