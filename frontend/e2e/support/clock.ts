/**
 * Deterministic time for E2E and screenshot tests (BLU-006 §13.3: frozen clock).
 *
 * `freezeClock(page)` fixes `Date.now()` / `new Date()` in the page at `FROZEN_NOW` before any
 * script runs, while timers keep running so the app still renders. Call it before `page.goto`.
 */
import type { Page } from "@playwright/test";

/** Mid-month, mid-day UTC: far from day/month boundaries in every time zone we test. */
export const FROZEN_NOW = "2026-12-09T15:04:05Z";

export async function freezeClock(page: Page, isoInstant: string = FROZEN_NOW): Promise<void> {
  await page.clock.setFixedTime(new Date(isoInstant));
}
