/**
 * Plain-language retry windows for `429 rate_limited` answers (CON-001 §6 `Retry-After`).
 *
 * Design decisions:
 * - The window always comes from the server's `Retry-After`; nothing here hard-codes a limit.
 * - Rounds UP so the user is never told to retry too early; whole units only
 *   ("1 minute", "45 seconds", "2 hours"), per BLU-006 §5 plain language.
 *
 * @example
 * ```ts
 * formatRetryWindow(45);   // "45 seconds"
 * formatRetryWindow(61);   // "2 minutes"
 * formatRetryWindow(3600); // "1 hour"
 * ```
 */
const SECONDS_PER_MINUTE = 60;
const SECONDS_PER_HOUR = 3600;

function plural(count: number, unit: string): string {
  return `${String(count)} ${unit}${count === 1 ? "" : "s"}`;
}

/** "45 seconds", "2 minutes", "1 hour". Non-positive or non-finite input reads "a moment". */
export function formatRetryWindow(seconds: number): string {
  if (!Number.isFinite(seconds) || seconds <= 0) return "a moment";
  if (seconds < SECONDS_PER_MINUTE) return plural(Math.ceil(seconds), "second");
  if (seconds < SECONDS_PER_HOUR) return plural(Math.ceil(seconds / SECONDS_PER_MINUTE), "minute");
  return plural(Math.ceil(seconds / SECONDS_PER_HOUR), "hour");
}
