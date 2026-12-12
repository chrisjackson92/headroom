/**
 * User-facing copy for failed loads, keyed by CON-001 §3.2 / CON-002 error `code`
 * (BLU-004 §8, BLU-006 §5 voice: say what happened and what to do; no blame, no jargon).
 *
 * Design decisions:
 * - Server `detail` is never shown for 5xx (BLU-004 §8); the generic message plus `traceId`
 *   is shown instead.
 * - Unknown codes and network failures fall back to a generic, actionable message.
 *
 * @example
 * ```ts
 * errorMessage(toApiError(502, problem(502, "provider_unavailable")));
 * // "Your bank is temporarily unavailable. Try again in a few minutes."
 * ```
 */
import { formatRetryWindow } from "@/lib/retry-window";

import { ApiError } from "./problem";

export const GENERIC_LOAD_ERROR = "We couldn’t load this. Check your connection, then try again.";

const MESSAGES_BY_CODE: Readonly<Record<string, string>> = {
  unauthenticated: "Your session ended. Sign in again to continue.",
  forbidden: "You don’t have access to this.",
  not_found: "We couldn’t find this. It may have been deleted.",
  rate_limited: "Too many requests. Wait a moment, then try again.",
  provider_unavailable: "Your bank is temporarily unavailable. Try again in a few minutes.",
  demo_restricted: "Not available in the demo.",
  mfa_required_for_action: "Turn on two-step verification in Security settings to do this.",
};

/** The message to show for a failed query or action. */
export function errorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) return GENERIC_LOAD_ERROR;
  return MESSAGES_BY_CODE[error.code] ?? GENERIC_LOAD_ERROR;
}

export const GENERIC_ACTION_ERROR = "Something went wrong. Try again in a moment.";

const ACTION_MESSAGES_BY_CODE: Readonly<Record<string, string>> = {
  forbidden: "You don’t have access to do this.",
  demo_restricted: "Not available in the demo.",
  mfa_required_for_action: "Turn on two-step verification in Security settings to do this.",
  conflict: "That can’t be done right now. Refresh the page and try again.",
  real_linking_disabled:
    "Linking real accounts isn’t turned on for your account yet. You can still try a sandbox account.",
  connection_reauth_required: "This linked account needs to be reconnected first.",
  duplicate_connection: "You’ve already linked this account.",
  provider_unavailable: "Your bank is temporarily unavailable. Try again in a few minutes.",
};

/**
 * The message for a failed ACTION (submit, save), as opposed to a failed load. A `429` states
 * the server's `Retry-After` window instead of a fixed figure (CON-001 §6). 5xx never shows
 * server `detail`; `errorReference` supplies the trace id.
 */
export function actionErrorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) return GENERIC_ACTION_ERROR;
  if (error.code === "rate_limited") {
    return error.retryAfterSeconds === undefined
      ? "Too many attempts. Wait a moment, then try again."
      : `Too many attempts. Try again in ${formatRetryWindow(error.retryAfterSeconds)}.`;
  }
  return ACTION_MESSAGES_BY_CODE[error.code] ?? GENERIC_ACTION_ERROR;
}

/** The `traceId` to show in small text for server errors (BLU-006 §6), else undefined. */
export function errorReference(error: unknown): string | undefined {
  return error instanceof ApiError && error.isServerError ? error.traceId : undefined;
}
