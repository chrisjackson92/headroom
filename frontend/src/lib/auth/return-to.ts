/**
 * `returnTo` handling for sign-in redirects (BLU-004 §4.2, CON-001 §2.1).
 *
 * SECURITY-CRITICAL: requires independent review (open-redirect defence).
 *
 * Design decisions:
 * - ONLY same-origin relative paths are accepted. The value is resolved against the current
 *   origin with `URL`, and accepted only if the result is on that origin AND the input started
 *   with a single `/`. That rejects absolute URLs (`https://evil.example`), protocol-relative
 *   URLs (`//evil.example`), backslash tricks (`/\evil.example`, which browsers treat as `//`),
 *   `javascript:` and `data:` URLs, and values with control characters or tabs/newlines that
 *   some browsers strip before parsing.
 * - Anything rejected, empty, or pointing back at the sign-in pages falls back to `fallback`,
 *   so a bad value never produces an error page and a sign-in loop is impossible.
 * - The result is rebuilt from `pathname + search + hash` of the parsed URL, never returned
 *   as the raw input.
 *
 * Failure modes: returns the fallback; never throws.
 *
 * @example
 * ```ts
 * safeReturnTo("/budget/2026-12?x=1"); // "/budget/2026-12?x=1"
 * safeReturnTo("//evil.example/x");    // "/dashboard"
 * ```
 */
import { isLoginPath } from "@/lib/api/client";

export const DEFAULT_RETURN_TO = "/dashboard";
export const RETURN_TO_PARAM = "returnTo";
/** Longest accepted value; a longer one is not a real route and is dropped. */
const MAX_LENGTH = 2048;
const LAST_CONTROL_CODE = 0x1f;
const DELETE_CODE = 0x7f;
/** Public pages that must never be a post-sign-in destination (would loop or confuse). */
const PUBLIC_ONLY_PATHS: readonly string[] = [
  "/register",
  "/forgot-password",
  "/reset-password",
  "/confirm-email",
];

/** ASCII control characters (including tab and newline) and DEL. */
function hasControlCharacter(value: string): boolean {
  for (let index = 0; index < value.length; index += 1) {
    const code = value.charCodeAt(index);
    if (code <= LAST_CONTROL_CODE || code === DELETE_CODE) return true;
  }
  return false;
}

/** Cheap lexical check before parsing: one leading slash (not `//`), no backslash or controls. */
function looksLikeLocalPath(raw: string): boolean {
  if (raw.length === 0 || raw.length > MAX_LENGTH) return false;
  if (!raw.startsWith("/") || raw.startsWith("//")) return false;
  return !raw.includes("\\") && !hasControlCharacter(raw);
}

function isPublicOnly(pathname: string): boolean {
  return isLoginPath(pathname) || PUBLIC_ONLY_PATHS.includes(pathname);
}

/**
 * Returns a safe in-app destination for a user-supplied `returnTo`, or `fallback`.
 *
 * @param raw      the query-string value (untrusted)
 * @param fallback destination when `raw` is missing or unsafe
 * @param origin   the app origin (parameter for tests; defaults to the page origin)
 */
export function safeReturnTo(
  raw: string | null | undefined,
  fallback: string = DEFAULT_RETURN_TO,
  origin: string = window.location.origin,
): string {
  if (raw === null || raw === undefined || !looksLikeLocalPath(raw)) return fallback;
  let parsed: URL;
  try {
    parsed = new URL(raw, origin);
  } catch {
    return fallback;
  }
  if (parsed.origin !== origin || isPublicOnly(parsed.pathname)) return fallback;
  return `${parsed.pathname}${parsed.search}${parsed.hash}`;
}

/**
 * Builds `/login?returnTo=<current location>`, optionally with a notice code for the login page.
 * The current location is only ever used when it is itself a safe in-app path.
 */
export function loginUrl(
  location: { pathname: string; search: string; hash?: string },
  notice?: string,
): string {
  const params = new URLSearchParams();
  const here = safeReturnTo(`${location.pathname}${location.search}${location.hash ?? ""}`, "");
  if (here.length > 0) params.set(RETURN_TO_PARAM, here);
  if (notice !== undefined) params.set("notice", notice);
  const query = params.toString();
  return query.length > 0 ? `/login?${query}` : "/login";
}
