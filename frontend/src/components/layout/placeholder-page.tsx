/**
 * Placeholder body for routes whose feature lands in a later sprint (SPR-001-FE T-013).
 *
 * **Design decisions:**
 * - Renders the real `PageHeader`, so headings, titles, focus and axe checks are exercised now.
 * - Calm, plain copy (BLU-006 §5); no "coming soon" hype.
 *
 * Used by: every route module in `routes/` until its feature sprint replaces it.
 *
 * @example
 * ```tsx
 * <PlaceholderPage page={PAGES.goals} />
 * ```
 */
import type { PageEntry } from "@/routes/route-manifest";

import { PageHeader } from "./page-header";

interface PlaceholderPageProps {
  page: PageEntry;
}

export function PlaceholderPage({ page }: PlaceholderPageProps) {
  return (
    <article data-testid="placeholder-page">
      <PageHeader title={page.title} />
      <p className="text-text-secondary" data-testid="placeholder-note">
        This page isn’t available yet.
      </p>
    </article>
  );
}
