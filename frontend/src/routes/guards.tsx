/**
 * Route guards (BLU-004 §4.2). PLACEHOLDERS: both let every request through until SPR-002-FE
 * implements `useMe()` and the redirect to `/login?returnTo=` (BCK-001 item F-010).
 *
 * **Design decisions:**
 * - They exist now so the route tree already has its final shape; SPR-002 changes only these
 *   bodies, not the router.
 *
 * @example
 * ```tsx
 * { Component: RequireAuth, children: [...] }
 * ```
 */
import { Outlet } from "react-router";

/** Signed-in users only. Placeholder: renders the child routes. */
export function RequireAuth() {
  return <Outlet />;
}

/** Admins only; others see the not-found page. Placeholder: renders the child routes. */
export function RequireAdmin() {
  return <Outlet />;
}
