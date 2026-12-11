/**
 * Moves focus to the page `<h1>` when a page swaps its own content without a route change
 * (for example "Check your email" replacing the register form), so screen-reader and keyboard
 * users are taken to the new content (BLU-004 §6.2, WCAG 2.4.3).
 *
 * @example
 * ```tsx
 * function CheckYourEmail() { useFocusHeading(); return <PageHeader … />; }
 * ```
 */
import { useEffect } from "react";

import { MAIN_CONTENT_ID } from "@/components/layout/skip-link";

export function useFocusHeading(): void {
  useEffect(() => {
    document.getElementById(MAIN_CONTENT_ID)?.querySelector<HTMLElement>("h1")?.focus();
  }, []);
}
