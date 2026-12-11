/**
 * Moves focus to the page `<h1>` after client-side navigation (BLU-004 §6.2, BLU-006 §11), so
 * screen-reader and keyboard users start at the new page's heading instead of the old link.
 *
 * Design decisions:
 * - Skips the first render: on a fresh load the browser's normal order (skip link first) wins.
 * - Keyed on `pathname` only: changing a filter in the search params is not a new page.
 * - Falls back to `<main>` when a page has no `<h1>` (error states always have one).
 *
 * @example
 * ```tsx
 * function RootLayout() { useRouteFocus(); return <Outlet />; }
 * ```
 */
import { useEffect, useRef } from "react";
import { useLocation } from "react-router";

import { MAIN_CONTENT_ID } from "@/components/layout/skip-link";

export function useRouteFocus(): void {
  const { pathname } = useLocation();
  const previous = useRef<string | null>(null);

  useEffect(() => {
    const isFirstRender = previous.current === null;
    const changed = previous.current !== pathname;
    previous.current = pathname;
    if (isFirstRender || !changed) return;

    const main = document.getElementById(MAIN_CONTENT_ID);
    const target = main?.querySelector<HTMLElement>("h1") ?? main;
    target?.focus();
  }, [pathname]);
}
