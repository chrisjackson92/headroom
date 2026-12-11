/**
 * Authenticated app layout: skip link, sidebar (desktop), top bar, main, mobile tab bar
 * (BLU-004 §6.2, BLU-006 §3, §8).
 *
 * **Design decisions:**
 * - DOM order = visual order = tab order: skip link → sidebar → top bar → main → tab bar.
 * - `<main>` reserves space for the fixed mobile tab bar so content is never hidden under it.
 * - Content max width 1280 px (BLU-006 §3).
 *
 * Used by: `routes/router.tsx` (layout route under `RequireAuth`).
 *
 * @example
 * ```tsx
 * { Component: AppShell, children: [...appRoutes] }
 * ```
 */
import { Outlet } from "react-router";

import { IdleTimeoutDialog } from "./idle-timeout-dialog";
import { MobileTabBar } from "./mobile-tab-bar";
import { Sidebar } from "./sidebar";
import { MAIN_CONTENT_ID, SkipLink } from "./skip-link";
import { TopBar } from "./top-bar";

export function AppShell() {
  return (
    <div className="flex min-h-dvh" data-testid="app-shell">
      <SkipLink />
      <Sidebar />
      <div className="flex min-w-0 flex-1 flex-col">
        <TopBar />
        <main
          id={MAIN_CONTENT_ID}
          tabIndex={-1}
          className="mx-auto w-full max-w-[1280px] flex-1 px-4 pt-6
                     pb-[calc(var(--tabbar-height)+env(safe-area-inset-bottom)+1.5rem)]
                     md:px-8 md:pt-8 md:pb-8"
        >
          <Outlet />
        </main>
      </div>
      <MobileTabBar />
      <IdleTimeoutDialog />
    </div>
  );
}
