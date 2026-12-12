/**
 * Confirmation to disconnect a linked account (CON-002 §3 `DELETE /connections/{id}?mode=`, T-044).
 *
 * **Design decisions:**
 * - Disconnecting never happens on a single click: it opens this dialog, which names the
 *   institution and needs an explicit "Disconnect {name}" (BLU-006 §6, §14 #5).
 * - Default is "Keep my history" (BLU-006 §14 #3). "Also delete its data" is a deliberate second
 *   choice, worded as irreversible and shown with the destructive button style (text-safe token).
 * - A failure keeps the dialog open with the reason, so nothing looks done when it is not.
 *
 * Used by: `ConnectionItem`.
 *
 * @example
 * ```tsx
 * <DisconnectDialog connectionId={c.id} institutionName={c.institutionName} />
 * ```
 * Story: `components/domain/disconnect-dialog.stories.tsx`.
 */
import { Loader2 } from "lucide-react";
import { useId, useState } from "react";
import { toast } from "sonner";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";
import { useDisconnect } from "@/hooks/api/use-connections";
import { actionErrorMessage } from "@/lib/api/error-messages";
import type { DisconnectMode } from "@/lib/api/types";

const CHOICES = [
  {
    mode: "keepHistory",
    title: "Keep my history",
    hint: "We stop syncing. Your past transactions and balances stay so your reports still add up.",
  },
  {
    mode: "deleteData",
    title: "Also delete its data",
    hint: "Removes this connection’s accounts and transactions from Headroom. This can’t be undone.",
  },
] as const satisfies readonly { mode: DisconnectMode; title: string; hint: string }[];

interface DisconnectDialogProps {
  connectionId: string;
  institutionName: string;
  "data-testid"?: string;
}

export function DisconnectDialog({
  connectionId,
  institutionName,
  "data-testid": testId = "disconnect",
}: DisconnectDialogProps) {
  const name = useId();
  const disconnect = useDisconnect();
  const [open, setOpen] = useState(false);
  const [mode, setMode] = useState<DisconnectMode>("keepHistory");
  const [error, setError] = useState<string | null>(null);

  const confirm = () => {
    setError(null);
    disconnect.mutate(
      { id: connectionId, mode },
      {
        onSuccess: () => {
          setOpen(false);
          toast.success(
            mode === "keepHistory"
              ? `Disconnected ${institutionName}. Your history is kept.`
              : `Disconnected ${institutionName} and deleted its data.`,
          );
        },
        onError: (cause) => {
          setError(actionErrorMessage(cause));
        },
      },
    );
  };

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        setOpen(next);
        if (!next) {
          setMode("keepHistory");
          setError(null);
        }
      }}
    >
      <DialogTrigger asChild>
        <Button variant="outline" size="sm" data-testid={`${testId}-open`}>
          Disconnect<span className="sr-only"> {institutionName}</span>
        </Button>
      </DialogTrigger>
      <DialogContent data-testid={`${testId}-dialog`}>
        <DialogHeader>
          <DialogTitle>Disconnect {institutionName}?</DialogTitle>
          <DialogDescription>
            Headroom will stop importing from this linked account. Choose what happens to what’s
            already here.
          </DialogDescription>
        </DialogHeader>
        <fieldset className="grid gap-3">
          <legend className="sr-only">What should happen to your history?</legend>
          {CHOICES.map((choice) => (
            <div
              key={choice.mode}
              className="flex min-h-11 items-start gap-3 rounded-md border p-3"
            >
              <input
                type="radio"
                id={`${name}-${choice.mode}`}
                name={name}
                value={choice.mode}
                checked={mode === choice.mode}
                aria-describedby={`${name}-${choice.mode}-hint`}
                onChange={() => {
                  setMode(choice.mode);
                }}
                className="mt-0.5 size-5 accent-primary"
                data-testid={`${testId}-mode-${choice.mode}`}
              />
              <div>
                <label
                  htmlFor={`${name}-${choice.mode}`}
                  className="block cursor-pointer text-text-primary"
                >
                  {choice.title}
                </label>
                <p id={`${name}-${choice.mode}-hint`} className="text-small text-text-secondary">
                  {choice.hint}
                </p>
              </div>
            </div>
          ))}
        </fieldset>
        {error !== null && (
          <p role="alert" className="text-small text-destructive" data-testid={`${testId}-error`}>
            {error}
          </p>
        )}
        <DialogFooter>
          <DialogClose asChild>
            <Button variant="outline">Cancel</Button>
          </DialogClose>
          <Button
            variant={mode === "deleteData" ? "destructive" : "default"}
            onClick={confirm}
            disabled={disconnect.isPending}
            aria-busy={disconnect.isPending}
            data-testid={`${testId}-confirm`}
          >
            {disconnect.isPending && <Loader2 aria-hidden="true" className="animate-spin" />}
            Disconnect {institutionName}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
