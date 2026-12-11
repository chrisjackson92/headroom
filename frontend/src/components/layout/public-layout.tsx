/**
 * Layout for signed-out pages: brand header, centred card, footer with the privacy link
 * (BLU-004 §6.2).
 *
 * **Design decisions:**
 * - Content width 720 px (forms, BLU-006 §3); card padding 16 px mobile / 24 px desktop.
 * - The card is the only card on these pages (no nested cards, BLU-006 §3).
 *
 * Used by: `routes/router.tsx` (public layout route).
 *
 * @example
 * ```tsx
 * { Component: PublicLayout, children: [...publicRoutes] }
 * ```
 */
import { Link, Outlet } from "react-router";

import { PAGES } from "@/routes/route-manifest";

import { APP_NAME } from "./page-header";
import { MAIN_CONTENT_ID, SkipLink } from "./skip-link";

export function PublicLayout() {
  return (
    <div className="flex min-h-dvh flex-col" data-testid="public-layout">
      <SkipLink />
      <header className="mx-auto w-full max-w-[720px] px-4 py-4">
        <Link
          to={PAGES.landing.path}
          className="rounded-md py-2 text-heading-md text-text-primary"
          data-testid="public-brand"
        >
          {APP_NAME}
        </Link>
      </header>
      <main
        id={MAIN_CONTENT_ID}
        tabIndex={-1}
        className="mx-auto w-full max-w-[720px] flex-1 px-4 pb-8"
      >
        <div className="rounded-lg border bg-surface p-4 md:p-6" data-testid="public-card">
          <Outlet />
        </div>
      </main>
      <footer className="mx-auto w-full max-w-[720px] px-4 py-6 text-small">
        <Link
          to={PAGES.privacy.path}
          className="inline-flex min-h-6 items-center text-primary underline"
          data-testid="footer-privacy"
        >
          Privacy policy
        </Link>
      </footer>
    </div>
  );
}
