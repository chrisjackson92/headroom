/**
 * Not-found page: unknown URLs, and admin routes for non-admins (BLU-004 §4.2).
 *
 * **Design decisions:**
 * - The same page for "missing" and "not allowed", so the UI never reveals that an admin route
 *   exists (mirrors CON-001 §3.2: not owned → 404, never 403).
 *
 * @example
 * ```tsx
 * { path: "*", Component: NotFoundPage }
 * ```
 */
import { Link } from "react-router";

import { PageHeader } from "@/components/layout/page-header";
import { Button } from "@/components/ui/button";

import { NOT_FOUND_TITLE, PAGES } from "./route-manifest";

export function NotFoundPage() {
  return (
    <article data-testid="not-found-page">
      <PageHeader
        title={NOT_FOUND_TITLE}
        description="Check the address, or go to your dashboard."
      />
      <Button asChild data-testid="not-found-home">
        <Link to={PAGES.dashboard.path}>Go to dashboard</Link>
      </Button>
    </article>
  );
}

/** Route-module export for lazy loading. */
export { NotFoundPage as Component };
