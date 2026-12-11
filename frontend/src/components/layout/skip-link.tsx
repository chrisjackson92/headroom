/**
 * "Skip to main content" link: the first focusable element on every page (BLU-006 §11,
 * WCAG 2.4.1). Visually hidden until focused.
 *
 * **Design decisions:**
 * - Moves focus programmatically to `#main-content` (which has `tabIndex={-1}`), because some
 *   browsers scroll to a fragment target without moving the sequential focus point.
 *
 * Used by: `PublicLayout`, `AppShell`.
 *
 * @example
 * ```tsx
 * <SkipLink />
 * <main id="main-content" tabIndex={-1}>…</main>
 * ```
 */
import type { MouseEvent } from "react";

export const MAIN_CONTENT_ID = "main-content";

function focusMain(event: MouseEvent<HTMLAnchorElement>): void {
  const main = document.getElementById(MAIN_CONTENT_ID);
  if (main === null) return;
  event.preventDefault();
  main.focus();
}

export function SkipLink() {
  return (
    <a
      href={`#${MAIN_CONTENT_ID}`}
      onClick={focusMain}
      className="sr-only rounded-md bg-surface px-4 py-3 font-medium text-primary underline
                 focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50"
      data-testid="skip-link"
    >
      Skip to main content
    </a>
  );
}
