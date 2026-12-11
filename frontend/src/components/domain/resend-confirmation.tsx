/**
 * "Send a new link" for a confirmation email, with an announced result (T-028, CON-002 §1).
 *
 * **Design decisions:**
 * - The wording never reveals whether the address has an account: success always reads "If that
 *   address needs confirming, we've sent a new link" (CON-001 §2.5, no enumeration).
 * - A failed call (for example `429`, whose window comes from `Retry-After`) is shown inline
 *   with `role="alert"`; it is an action the user can retry, so it is not a toast (BLU-006 §9).
 * - The address is held in memory only; it is never written to storage.
 *
 * Used by: register (check your email), confirm-email (expired link), sign-in (unconfirmed).
 *
 * @example
 * ```tsx
 * <ResendConfirmation email="ada@example.com" />
 * ```
 * Story: `components/domain/resend-confirmation.stories.tsx`.
 */
import { OctagonX } from "lucide-react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { useResendConfirmation } from "@/hooks/api/use-auth";
import { actionErrorMessage } from "@/lib/api/error-messages";

import { StatusMessage } from "./status-message";

export const RESEND_CONFIRMED_MESSAGE =
  "If that address needs confirming, we’ve sent a new link. It can take a few minutes to arrive.";

interface ResendConfirmationProps {
  email: string;
}

export function ResendConfirmation({ email }: ResendConfirmationProps) {
  const resend = useResendConfirmation();
  return (
    <div className="grid gap-4" data-testid="resend-confirmation">
      <div>
        <Button
          type="button"
          variant="outline"
          disabled={resend.isPending}
          aria-busy={resend.isPending}
          onClick={() => {
            resend.mutate({ email });
          }}
          data-testid="resend-confirmation-button"
        >
          Send a new link
        </Button>
      </div>
      <StatusMessage
        message={resend.isSuccess ? RESEND_CONFIRMED_MESSAGE : null}
        data-testid="resend-confirmation-status"
      />
      {resend.isError && (
        <Alert variant="destructive" data-testid="resend-confirmation-error">
          <OctagonX aria-hidden="true" />
          <AlertDescription>{actionErrorMessage(resend.error)}</AlertDescription>
        </Alert>
      )}
    </div>
  );
}
