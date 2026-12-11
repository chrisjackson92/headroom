/**
 * The page's single `<h1>`, optional description and actions, plus the document `<title>`.
 *
 * **Design decisions:**
 * - Every page renders exactly one `<h1>` (BLU-006 §11). It has `tabIndex={-1}` so route focus
 *   management (`useRouteFocus`) can move focus to it after navigation (BLU-004 §6.2).
 * - React 19 hoists `<title>` into `<head>`, so each page owns its title without a helper.
 * - `actions` sit at the end of the header row: one primary action per view (BLU-006 §3).
 *
 * Used by: every route page. Related: BLU-004 §7.5 (`heading-xl`), BLU-006 §3, §11.
 *
 * @example
 * ```tsx
 * <PageHeader title="Goals" description="Savings goals and spending limits." />
 * ```
 * Story: `components/layout/page-header.stories.tsx`.
 */
import type { ReactNode } from "react";

import { cn } from "@/lib/cn";

export const APP_NAME = "Headroom";

interface PageHeaderProps {
  /** Visible page heading; also the start of the document title. */
  title: string;
  /** One short sentence under the heading. */
  description?: string;
  /** Primary action(s) for the page. */
  actions?: ReactNode;
  className?: string;
  /** The page is showing a form error summary: the document title gets an "Error: " prefix. */
  hasError?: boolean;
}

/** "Dashboard · Headroom"; the landing page is just "Headroom". With errors: "Error: …". */
export function documentTitle(title: string, hasError = false): string {
  const base = title === APP_NAME ? APP_NAME : `${title} · ${APP_NAME}`;
  return hasError ? `Error: ${base}` : base;
}

export function PageHeader({
  title,
  description,
  actions,
  className,
  hasError = false,
}: PageHeaderProps) {
  return (
    <header
      className={cn("mb-6 flex flex-wrap items-start justify-between gap-4 md:mb-8", className)}
      data-testid="page-header"
    >
      <title>{documentTitle(title, hasError)}</title>
      <div className="min-w-0">
        <h1
          tabIndex={-1}
          className="text-heading-xl text-text-primary outline-offset-4"
          data-testid="page-title"
        >
          {title}
        </h1>
        {description !== undefined && (
          <p className="mt-2 text-text-secondary" data-testid="page-description">
            {description}
          </p>
        )}
      </div>
      {actions !== undefined && (
        <div className="flex shrink-0 gap-2" data-testid="page-actions">
          {actions}
        </div>
      )}
    </header>
  );
}
