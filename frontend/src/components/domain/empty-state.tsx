/**
 * Empty state: why there is nothing here, plus at most one primary action (BLU-006 §5, §6;
 * Shopify Polaris content guidelines).
 *
 * **Design decisions:**
 * - Title says what is missing; description says how it fills up ("Link an account to import
 *   them automatically."). Never "Nothing here."
 * - `action` is a single element (one primary action per view, BLU-006 §3).
 *
 * Used by: `DataBoundary`.
 *
 * @example
 * ```tsx
 * <EmptyState
 *   title="No transactions yet"
 *   description="Link an account to import them automatically."
 *   action={<Button>Link account</Button>}
 * />
 * ```
 * Story: `components/domain/empty-state.stories.tsx`.
 */
import type { ReactNode } from "react";

interface EmptyStateProps {
  title: string;
  description?: string;
  action?: ReactNode;
  "data-testid"?: string;
}

export function EmptyState({
  title,
  description,
  action,
  "data-testid": testId = "empty-state",
}: EmptyStateProps) {
  return (
    <div className="flex flex-col items-start gap-2 py-6" data-testid={testId}>
      <p className="text-heading-md text-text-primary">{title}</p>
      {description !== undefined && <p className="text-text-secondary">{description}</p>}
      {action !== undefined && <div className="mt-2">{action}</div>}
    </div>
  );
}
