/**
 * Sticky top bar of the app shell (BLU-006 §8).
 *
 * **Design decisions:**
 * - Shows the brand on mobile (the sidebar is hidden there). The right-hand side holds the sync
 *   indicator (T-045) and the user menu.
 * - Height is `--header-height`, which `scroll-padding-top` also uses (WCAG 2.4.11).
 *
 * Used by: `AppShell`.
 *
 * @example
 * ```tsx
 * <TopBar />
 * ```
 */
import { Link } from "react-router";

import { SyncStatus } from "@/components/domain/sync-status";
import { PAGES } from "@/routes/route-manifest";

import { APP_NAME } from "./page-header";
import { UserMenu } from "./user-menu";

export function TopBar() {
  return (
    <header
      className="sticky top-0 z-30 flex h-(--header-height) items-center justify-between
                 border-b bg-surface px-4 md:px-6"
      data-testid="top-bar"
    >
      <Link
        to={PAGES.dashboard.path}
        className="rounded-md py-2 text-heading-md text-text-primary md:hidden"
        data-testid="top-bar-brand"
      >
        {APP_NAME}
      </Link>
      <div className="ml-auto flex min-w-0 items-center gap-2">
        <SyncStatus />
        <UserMenu />
      </div>
    </header>
  );
}
