/**
 * Sign out of every device (CON-002 §2 `POST /api/me/sessions/revoke-all`, T-032).
 *
 * **Design decisions:**
 * - A destructive action that names what it does and confirms in a dialog (BLU-006 §6).
 * - The API ends the CURRENT session too, so on success the client session ends with the
 *   `revoked-all` notice and `RequireAuth` returns the user to sign-in.
 * - Disabled for the demo user with an explanation (shared session).
 */
import { useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { useRevokeAllSessions } from "@/hooks/api/use-me";
import { useAuth } from "@/hooks/use-auth";
import { actionErrorMessage } from "@/lib/api/error-messages";

import { DemoNotice } from "./demo-notice";

export function Sessions({ isDemo }: { isDemo: boolean }) {
  const { endSessionWith } = useAuth();
  const revoke = useRevokeAllSessions();
  const [open, setOpen] = useState(false);

  const confirm = async () => {
    try {
      await revoke.mutateAsync();
      setOpen(false);
      endSessionWith("revoked-all");
    } catch {
      // The error is shown in the dialog from `revoke.error`.
    }
  };

  return (
    <section aria-labelledby="sessions-title" data-testid="sessions">
      <h2 id="sessions-title" className="mb-2 text-heading-md">
        Sessions
      </h2>
      {isDemo && <DemoNotice />}
      <p className="mb-4 text-text-secondary">
        Sign out everywhere if you lost a device or think someone else has your password. You’ll
        need to sign in again here too.
      </p>
      <Button
        variant="destructive"
        disabled={isDemo}
        onClick={() => {
          revoke.reset();
          setOpen(true);
        }}
        data-testid="revoke-all-open"
      >
        Sign out of all devices
      </Button>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent data-testid="revoke-all-dialog">
          <DialogHeader>
            <DialogTitle>Sign out of all devices?</DialogTitle>
            <DialogDescription>
              Every signed-in browser and device, including this one, will be signed out.
            </DialogDescription>
          </DialogHeader>
          {revoke.isError && (
            <p role="alert" className="text-small font-medium text-destructive">
              {actionErrorMessage(revoke.error)}
            </p>
          )}
          <DialogFooter>
            <Button
              variant="outline"
              onClick={() => {
                setOpen(false);
              }}
            >
              Cancel
            </Button>
            <Button
              variant="destructive"
              disabled={revoke.isPending}
              onClick={() => {
                void confirm();
              }}
              data-testid="revoke-all-confirm"
            >
              Sign out everywhere
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </section>
  );
}
