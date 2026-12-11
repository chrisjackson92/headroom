/**
 * Idle-timeout warning (WCAG 2.2.1 Timing Adjustable, CON-001 §2.1, T-033).
 *
 * **Design decisions:**
 * - Appears 2 minutes before the server's 30-minute idle timeout. "Stay signed in" calls
 *   `GET /api/auth/me`, which renews the sliding session; Escape does the same, so the safe
 *   action is always the easy one.
 * - `role="alertdialog"` with a description: the warning is read out once on open. The
 *   countdown is a `role="timer"` (not live), so a screen reader is not interrupted every
 *   second; the visible text shows the exact time.
 * - When the time runs out the client session ends with the `idle` notice and `RequireAuth`
 *   shows the sign-in page explaining why.
 *
 * SECURITY-CRITICAL: requires independent review
 *
 * Used by: `AppShell`.
 */
import { useRef, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { useMe } from "@/hooks/api/use-auth";
import { useAuth } from "@/hooks/use-auth";
import { useIdleTimeout } from "@/hooks/use-idle-timeout";

/** CON-001 §2.1: 30 minutes sliding. */
export const IDLE_TIMEOUT_MS = 30 * 60 * 1000;
/** How long before expiry the warning shows. */
export const IDLE_WARNING_MS = 2 * 60 * 1000;

const MS_PER_SECOND = 1000;

/** "1 minute 5 seconds", "45 seconds". */
export function formatRemaining(ms: number): string {
  // A Date does the minute/second split (no arithmetic); the idle window is under an hour.
  const rounded = new Date(Math.max(0, Math.ceil(ms / MS_PER_SECOND)) * MS_PER_SECOND);
  const minutes = rounded.getUTCMinutes();
  const seconds = rounded.getUTCSeconds();
  const m = minutes === 1 ? "1 minute" : `${String(minutes)} minutes`;
  const s = seconds === 1 ? "1 second" : `${String(seconds)} seconds`;
  if (minutes === 0) return s;
  return seconds === 0 ? m : `${m} ${s}`;
}

interface IdleTimeoutDialogProps {
  idleMs?: number;
  warnBeforeMs?: number;
}

export function IdleTimeoutDialog({
  idleMs = IDLE_TIMEOUT_MS,
  warnBeforeMs = IDLE_WARNING_MS,
}: IdleTimeoutDialogProps) {
  const { endSessionWith, signOut } = useAuth();
  const me = useMe();
  const stayRef = useRef<HTMLButtonElement>(null);
  const [extendFailed, setExtendFailed] = useState(false);
  const { remainingMs, isWarning } = useIdleTimeout({
    idleMs,
    warnBeforeMs,
    onExpire: () => {
      endSessionWith("idle");
    },
  });

  const stay = async () => {
    setExtendFailed(false);
    const result = await me.refetch();
    // A refetch that errors leaves the dialog open; a 401 is handled by the API client.
    if (result.isError) setExtendFailed(true);
  };

  return (
    <Dialog
      open={isWarning && remainingMs > 0}
      onOpenChange={(open) => {
        if (!open) void stay();
      }}
    >
      <DialogContent
        role="alertdialog"
        data-testid="idle-dialog"
        onOpenAutoFocus={(event) => {
          // The safe action gets focus, not the first button in the DOM.
          event.preventDefault();
          stayRef.current?.focus();
        }}
      >
        <DialogHeader>
          <DialogTitle>Still there?</DialogTitle>
          <DialogDescription>
            For your security, you’ll be signed out soon because you haven’t been in touch with the
            server for a while.
          </DialogDescription>
        </DialogHeader>
        <p className="text-body" role="timer" data-testid="idle-remaining">
          Signing out in {formatRemaining(remainingMs)}.
        </p>
        {extendFailed && (
          <p role="alert" className="text-small font-medium text-destructive">
            We couldn’t reach the server. Check your connection and try again.
          </p>
        )}
        <DialogFooter>
          <Button
            variant="outline"
            onClick={() => {
              void signOut();
            }}
            data-testid="idle-signout"
          >
            Sign out now
          </Button>
          <Button
            onClick={() => {
              void stay();
            }}
            disabled={me.isFetching}
            ref={stayRef}
            data-testid="idle-stay"
          >
            Stay signed in
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
