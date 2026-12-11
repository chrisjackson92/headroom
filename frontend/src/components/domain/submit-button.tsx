/**
 * The form's one primary action (BLU-006 §3): full width on mobile, natural width on desktop.
 *
 * **Design decisions:**
 * - While `pending` it is disabled, shows a spinner and says what is happening ("Signing in…"),
 *   giving feedback inside 400 ms (BLU-006 §6, Doherty threshold).
 * - Disabled stays focusable-looking but never submits twice; `aria-busy` tells assistive tech.
 * - Verb + object labels ("Create account"), never "Submit" (BLU-006 §5).
 *
 * @example
 * ```tsx
 * <SubmitButton pending={login.isPending} pendingLabel="Signing in…">Sign in</SubmitButton>
 * ```
 * Story: `components/domain/submit-button.stories.tsx`.
 */
import { Loader2 } from "lucide-react";
import type { ComponentProps } from "react";

import { Button } from "@/components/ui/button";
import { cn } from "@/lib/cn";

interface SubmitButtonProps extends Omit<ComponentProps<typeof Button>, "type"> {
  pending?: boolean;
  /** Shown instead of the children while pending. */
  pendingLabel?: string;
}

export function SubmitButton({
  pending = false,
  pendingLabel,
  disabled,
  className,
  children,
  ...props
}: SubmitButtonProps) {
  return (
    <Button
      type="submit"
      disabled={pending || disabled === true}
      aria-busy={pending}
      className={cn("max-md:h-11 max-md:w-full", className)}
      {...props}
    >
      {pending && <Loader2 aria-hidden="true" className="animate-spin" />}
      {pending && pendingLabel !== undefined ? pendingLabel : children}
    </Button>
  );
}
