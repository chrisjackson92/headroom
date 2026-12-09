/**
 * Error state for a data region: what happened, what to do, and "Try again" (BLU-006 §6).
 *
 * **Design decisions:**
 * - Copy comes from `errorMessage(code)`; 5xx never shows server `detail`, only the `traceId`
 *   in small text (BLU-004 §8).
 * - `role="alert"` announces the failure once; the retry button is the single action.
 * - Status colour is paired with an icon and words, never colour alone (BLU-004 §7.2).
 *
 * Used by: `DataBoundary`. Related: `lib/api/error-messages.ts`.
 *
 * @example
 * ```tsx
 * <ErrorState error={query.error} onRetry={() => void query.refetch()} />
 * ```
 * Story: `components/domain/error-state.stories.tsx`.
 */
import { OctagonX } from "lucide-react";

import { Button } from "@/components/ui/button";
import { errorMessage, errorReference } from "@/lib/api/error-messages";

interface ErrorStateProps {
  error: unknown;
  onRetry: () => void;
  /** Retry in progress: the button shows a busy state. */
  isRetrying?: boolean;
  "data-testid"?: string;
}

export function ErrorState({
  error,
  onRetry,
  isRetrying = false,
  "data-testid": testId = "error-state",
}: ErrorStateProps) {
  const reference = errorReference(error);
  return (
    <div role="alert" className="flex flex-col items-start gap-3 py-6" data-testid={testId}>
      <p className="flex items-center gap-2 text-text-primary">
        <OctagonX aria-hidden="true" className="size-5 shrink-0 text-status-critical" />
        {errorMessage(error)}
      </p>
      <Button
        variant="outline"
        onClick={onRetry}
        disabled={isRetrying}
        aria-busy={isRetrying}
        data-testid={`${testId}-retry`}
      >
        Try again
      </Button>
      {reference !== undefined && (
        <p className="text-small text-text-secondary" data-testid={`${testId}-reference`}>
          Reference: <span className="font-mono">{reference}</span>
        </p>
      )}
    </div>
  );
}
