/**
 * "Sync now" for one connection (CON-002 §3 `POST /connections/{id}/sync`, T-044).
 *
 * **Design decisions:**
 * - The server limits syncs (6 per hour, CON-001 §6). On `429` the button is disabled for the
 *   server's `Retry-After` window and says how long is left; nothing here hard-codes the limit.
 * - `409 connection_reauth_required` is not a failure to retry: it says the link needs
 *   reconnecting first, and the connections list refreshes so "Reconnect" appears.
 * - Success is acknowledged in a polite status line and a toast within 400 ms (BLU-006 §6).
 *
 * Used by: `ConnectionItem`.
 *
 * @example
 * ```tsx
 * <SyncButton connectionId={connection.id} institutionName={connection.institutionName} />
 * ```
 * Story: `components/domain/sync-button.stories.tsx`.
 */
import { Loader2, RefreshCw } from "lucide-react";
import { useState } from "react";
import { toast } from "sonner";

import { Button } from "@/components/ui/button";
import { useSyncConnection } from "@/hooks/api/use-connections";
import { useCountdown } from "@/hooks/use-countdown";
import { actionErrorMessage } from "@/lib/api/error-messages";
import { ApiError } from "@/lib/api/problem";
import { formatRetryWindow } from "@/lib/retry-window";

/** Used only when a 429 arrives without `Retry-After` (it should not): wait a minute. */
const FALLBACK_WAIT_SECONDS = 60;

interface SyncButtonProps {
  connectionId: string;
  institutionName: string;
  "data-testid"?: string;
}

export function SyncButton({
  connectionId,
  institutionName,
  "data-testid": testId = "sync-button",
}: SyncButtonProps) {
  const sync = useSyncConnection();
  const wait = useCountdown();
  const [message, setMessage] = useState("");

  const run = () => {
    setMessage("");
    sync.mutate(connectionId, {
      onSuccess: () => {
        toast.success(`Syncing ${institutionName}. New transactions will appear shortly.`);
        setMessage("Sync started.");
      },
      onError: (error) => {
        if (error instanceof ApiError && error.code === "rate_limited") {
          wait.start(error.retryAfterSeconds ?? FALLBACK_WAIT_SECONDS);
        }
        setMessage(actionErrorMessage(error));
      },
    });
  };

  return (
    <div className="grid justify-items-start gap-1">
      <Button
        variant="outline"
        size="sm"
        onClick={run}
        disabled={sync.isPending || wait.isRunning}
        aria-busy={sync.isPending}
        data-testid={testId}
      >
        {sync.isPending ? (
          <Loader2 aria-hidden="true" className="animate-spin" />
        ) : (
          <RefreshCw aria-hidden="true" />
        )}
        Sync now
        <span className="sr-only"> for {institutionName}</span>
      </Button>
      <p role="status" className="text-small text-text-secondary" data-testid={`${testId}-status`}>
        {wait.isRunning
          ? `You can sync again in ${formatRetryWindow(wait.remainingSeconds)}.`
          : message}
      </p>
    </div>
  );
}
