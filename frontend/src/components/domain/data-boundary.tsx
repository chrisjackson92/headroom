/**
 * Renders one of the four data states for a query: loading, error, empty, content
 * (BLU-004 §5.1, BLU-006 §6).
 *
 * **Design decisions:**
 * - Loading: `aria-busy="true"` immediately; the skeleton (matching the final layout) appears
 *   only after 300 ms so fast responses don't flash (BLU-006 §6). The skeleton is announced
 *   once via `role="status"` with "Loading {label}…".
 * - Error: `ErrorState` with "Try again" wired to `refetch` (GOV-004).
 * - Empty: decided by `isEmpty(data)`; defaults to "empty array". Shows `empty` content.
 * - Content: `children(data)`, typed from the query, so callers never handle `undefined`.
 * - Takes a structural `query` (TanStack Query result shape) so it works with any hook.
 *
 * Used by: every data component (later sprints).
 *
 * @example
 * ```tsx
 * <DataBoundary
 *   query={useGoals()}
 *   label="goals"
 *   skeleton={<GoalsSkeleton />}
 *   empty={<EmptyState title="No goals yet" action={<NewGoalButton />} />}
 * >
 *   {(goals) => <GoalList goals={goals} />}
 * </DataBoundary>
 * ```
 * Story: `components/domain/data-boundary.stories.tsx`.
 */
import type { ReactNode } from "react";

import { useDelayedFlag } from "@/hooks/use-delayed-flag";

import { ErrorState } from "./error-state";

/** Skeleton delay (BLU-006 §6). */
export const SKELETON_DELAY_MS = 300;

/** The subset of a TanStack Query result that the boundary needs. */
export interface BoundaryQuery<T> {
  isPending: boolean;
  isError: boolean;
  isRefetching?: boolean;
  error: unknown;
  data: T | undefined;
  refetch: () => unknown;
}

interface DataBoundaryProps<T> {
  query: BoundaryQuery<T>;
  /** Lower-case noun for the loading announcement: "Loading goals…". */
  label: string;
  /** Placeholder shaped like the content. */
  skeleton: ReactNode;
  /** Shown when `isEmpty(data)`. */
  empty?: ReactNode;
  /** Defaults to "is an empty array". */
  isEmpty?: (data: T) => boolean;
  children: (data: T) => ReactNode;
  /** Override for tests and stories; defaults to 300 ms. */
  skeletonDelayMs?: number;
  "data-testid"?: string;
}

function isEmptyArray(data: unknown): boolean {
  return Array.isArray(data) && data.length === 0;
}

interface LoadingRegionProps {
  label: string;
  skeleton: ReactNode;
  delayMs: number;
  testId: string;
}

/** Busy region whose skeleton appears only after `delayMs`. */
function LoadingRegion({ label, skeleton, delayMs, testId }: LoadingRegionProps) {
  const showSkeleton = useDelayedFlag(true, delayMs);
  return (
    <div aria-busy="true" data-testid={`${testId}-loading`}>
      {showSkeleton && (
        <div role="status" data-testid={`${testId}-skeleton`}>
          <span className="sr-only">Loading {label}…</span>
          {skeleton}
        </div>
      )}
    </div>
  );
}

export function DataBoundary<T>({
  query,
  label,
  skeleton,
  empty,
  isEmpty = isEmptyArray,
  children,
  skeletonDelayMs = SKELETON_DELAY_MS,
  "data-testid": testId = "data-boundary",
}: DataBoundaryProps<T>) {
  if (query.isPending) {
    return (
      <LoadingRegion label={label} skeleton={skeleton} delayMs={skeletonDelayMs} testId={testId} />
    );
  }

  if (query.isError || query.data === undefined) {
    return (
      <ErrorState
        error={query.error}
        onRetry={() => {
          void query.refetch();
        }}
        isRetrying={query.isRefetching ?? false}
        data-testid={`${testId}-error`}
      />
    );
  }

  if (empty !== undefined && isEmpty(query.data)) {
    return <div data-testid={`${testId}-empty`}>{empty}</div>;
  }

  return <div data-testid={`${testId}-content`}>{children(query.data)}</div>;
}
