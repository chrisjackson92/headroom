/**
 * Shows newly generated recovery codes exactly once, with copy and download (T-032).
 *
 * SECURITY-CRITICAL: requires independent review (secret material on screen).
 *
 * **Design decisions:**
 * - The codes exist only in the `codes` prop, which the parent takes from a mutation result and
 *   discards on close (`mutation.reset()`). Nothing is written to storage, the query cache, the
 *   URL or the console. The download is a transient Blob URL, revoked straight away.
 * - It cannot be dismissed by accident: outside clicks and Escape are ignored; the only way out
 *   is the explicit "I’ve saved these codes" button (the codes are not shown again).
 * - Focus starts on the heading's description via Radix; the codes are a real list, readable by
 *   screen readers, and copy/download results are announced in a status region.
 *
 * Used by: Settings › Security (enable MFA, regenerate codes).
 *
 * @example
 * ```tsx
 * <RecoveryCodesDialog codes={enable.data.recoveryCodes} onClose={() => enable.reset()} />
 * ```
 * Story: `components/domain/recovery-codes-dialog.stories.tsx`.
 */
import { Copy, Download } from "lucide-react";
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

interface RecoveryCodesDialogProps {
  /** The codes to show; `null` keeps the dialog closed. */
  codes: readonly string[] | null;
  onClose: () => void;
}

const FILE_NAME = "headroom-recovery-codes.txt";

/** Saves text as a file through a short-lived Blob URL. */
function downloadText(text: string): void {
  const url = URL.createObjectURL(new Blob([text], { type: "text/plain" }));
  const link = document.createElement("a");
  link.href = url;
  link.download = FILE_NAME;
  link.click();
  URL.revokeObjectURL(url);
}

export function RecoveryCodesDialog({ codes, onClose }: RecoveryCodesDialogProps) {
  const [status, setStatus] = useState("");
  const text = codes?.join("\n") ?? "";

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(text);
      setStatus("Copied to the clipboard.");
    } catch {
      setStatus("Couldn’t copy. Select the codes and copy them by hand, or download them.");
    }
  };

  return (
    <Dialog open={codes !== null}>
      <DialogContent
        showCloseButton={false}
        onInteractOutside={(event) => {
          event.preventDefault();
        }}
        onEscapeKeyDown={(event) => {
          event.preventDefault();
        }}
        data-testid="recovery-codes-dialog"
      >
        <DialogHeader>
          <DialogTitle>Save your recovery codes</DialogTitle>
          <DialogDescription>
            Each code works once if you can’t use your authenticator app. We won’t show them again,
            so save them somewhere safe now.
          </DialogDescription>
        </DialogHeader>
        <ul
          className="grid grid-cols-2 gap-2 rounded-md border p-4 font-mono text-small"
          aria-label="Recovery codes"
          data-testid="recovery-codes-list"
        >
          {codes?.map((code) => (
            <li key={code}>{code}</li>
          ))}
        </ul>
        <div className="flex flex-wrap gap-2">
          <Button
            type="button"
            variant="outline"
            onClick={() => {
              void copy();
            }}
            data-testid="recovery-codes-copy"
          >
            <Copy aria-hidden="true" /> Copy codes
          </Button>
          <Button
            type="button"
            variant="outline"
            onClick={() => {
              downloadText(`${text}\n`);
              setStatus("Download started.");
            }}
            data-testid="recovery-codes-download"
          >
            <Download aria-hidden="true" /> Download codes
          </Button>
        </div>
        <p role="status" className="min-h-5 text-small text-text-secondary">
          {status}
        </p>
        <DialogFooter>
          <Button
            type="button"
            onClick={() => {
              setStatus("");
              onClose();
            }}
            data-testid="recovery-codes-done"
          >
            I’ve saved these codes
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
