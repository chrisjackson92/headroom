/**
 * The typed API client: openapi-fetch over the generated `schema.d.ts` (BLU-004 §3.2).
 *
 * SECURITY-CRITICAL: requires independent review (CSRF header, session-expiry handling).
 *
 * Design decisions:
 * - Same origin with the session cookie (`credentials: "same-origin"`, CON-001 §1, §2.1).
 *   `baseUrl` is the page origin, which is the same origin as a relative URL in the browser and
 *   also gives absolute URLs under test runners.
 * - CSRF (CON-001 §2.2): `X-XSRF-TOKEN` = the `XSRF-TOKEN` cookie on every UNSAFE method.
 *   Safe methods (GET, HEAD, OPTIONS, TRACE) never carry it.
 * - 401 anywhere except the sign-in pages dispatches `hr:unauthenticated`; the AuthProvider
 *   (SPR-002) clears the cache and routes to /login (BLU-004 §4.1 step 4). On `/login*` a 401 is
 *   the expected "wrong password" answer and must not loop.
 *
 * Failure modes: a missing XSRF cookie sends an empty header, so the API answers 400 and the
 * caller sees an `ApiError` (never a silent success).
 */
import createClient, { type Middleware } from "openapi-fetch";

import type { paths } from "./schema";

export const CSRF_COOKIE = "XSRF-TOKEN";
export const CSRF_HEADER = "X-XSRF-TOKEN";
export const UNAUTHENTICATED_EVENT = "hr:unauthenticated";
const HTTP_UNAUTHORIZED = 401;
const SAFE_METHODS: ReadonlySet<string> = new Set(["GET", "HEAD", "OPTIONS", "TRACE"]);
const LOGIN_PATH = "/login";

/** Reads one cookie value from `document.cookie`, or `null` when absent. */
export function readCookie(name: string, cookies: string = document.cookie): string | null {
  for (const part of cookies.split(";")) {
    const [rawName, ...rest] = part.trim().split("=");
    if (rawName === name) return decodeURIComponent(rest.join("="));
  }
  return null;
}

/** True for `/login` and its sub-routes (`/login/mfa`), not for e.g. `/loginhelp`. */
export function isLoginPath(pathname: string): boolean {
  return pathname === LOGIN_PATH || pathname.startsWith(`${LOGIN_PATH}/`);
}

/** Adds the antiforgery header to unsafe methods only (CON-001 §2.2). */
export const csrfMiddleware: Middleware = {
  onRequest({ request }) {
    if (SAFE_METHODS.has(request.method.toUpperCase())) return request;
    request.headers.set(CSRF_HEADER, readCookie(CSRF_COOKIE) ?? "");
    return request;
  },
};

/** Announces an ended session, except on the sign-in pages (BLU-004 §3.2). */
export const unauthenticatedMiddleware: Middleware = {
  onResponse({ response }) {
    if (response.status === HTTP_UNAUTHORIZED && !isLoginPath(window.location.pathname)) {
      window.dispatchEvent(new CustomEvent(UNAUTHENTICATED_EVENT));
    }
    return response;
  },
};

/**
 * The application's API client.
 *
 * @example
 * ```ts
 * const ready = unwrap(await api.GET("/health/ready", { parseAs: "text" }));
 * ```
 */
export const api = createClient<paths>({
  baseUrl: window.location.origin,
  credentials: "same-origin",
});
api.use(csrfMiddleware, unauthenticatedMiddleware);
