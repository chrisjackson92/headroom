/**
 * Counts consecutive failed sign-ins in THIS browser tab, to show the generic lockout hint after
 * three (CON-001 §2.4, BLU-004 §4.1 step 6).
 *
 * Design decisions:
 * - Memory only (a module variable): a reload resets it, and nothing about sign-in attempts is
 *   written to storage.
 * - It never says whether the account exists or is locked; it only counts attempts made here.
 *
 * @example
 * ```ts
 * if (recordFailedLogin() >= LOCKOUT_HINT_THRESHOLD) showHint();
 * ```
 */
export const LOCKOUT_HINT_THRESHOLD = 3;

let failures = 0;

/** Records a failed attempt and returns the new count. */
export function recordFailedLogin(): number {
  failures += 1;
  return failures;
}

/** Clears the count (successful sign-in, or tests). */
export function resetFailedLogins(): void {
  failures = 0;
}

/** True once enough attempts have failed to show the hint. */
export function shouldShowLockoutHint(count: number): boolean {
  return count >= LOCKOUT_HINT_THRESHOLD;
}
