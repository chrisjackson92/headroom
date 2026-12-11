/**
 * A polite live region for status messages that must be announced, even when they are present
 * on arrival (for example "Your password has been changed" on the sign-in page).
 *
 * **Design decisions:**
 * - Screen readers announce changes inside a live region that already exists; text that is
 *   rendered together with its container is often missed. So the container renders first and
 *   the text is put in a moment later (`ANNOUNCE_DELAY_MS`).
 * - The text is visible to everyone as soon as it is set; it is not visually hidden.
 * - Feedback within 400 ms (BLU-006 §6): the delay is far below that.
 *
 * Used by: sign-in notices, resend and forgot-password confirmations.
 *
 * @example
 * ```tsx
 * <StatusMessage message="Your password has been changed." data-testid="login-notice" />
 * ```
 * Story: `components/domain/status-message.stories.tsx`.
 */
import { CircleCheck } from "lucide-react";
import { useEffect, useState } from "react";

const ANNOUNCE_DELAY_MS = 100;

interface StatusMessageProps {
  /** The text to announce; `null`/empty clears the region. */
  message: string | null | undefined;
  "data-testid"?: string;
}

export function StatusMessage({
  message,
  "data-testid": testId = "status-message",
}: StatusMessageProps) {
  const [shown, setShown] = useState("");

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setShown(message ?? "");
    }, ANNOUNCE_DELAY_MS);
    return () => {
      window.clearTimeout(timer);
    };
  }, [message]);

  return (
    <div role="status" data-testid={testId}>
      {shown.length > 0 && (
        <p className="mb-6 flex items-start gap-2 rounded-md border p-4 text-text-primary">
          <CircleCheck aria-hidden="true" className="mt-0.5 size-5 shrink-0 text-status-good" />
          <span>{shown}</span>
        </p>
      )}
    </div>
  );
}
