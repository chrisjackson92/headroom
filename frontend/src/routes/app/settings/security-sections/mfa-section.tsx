/**
 * Two-step verification: enrol, regenerate recovery codes, turn off (CON-002 §2, T-032).
 *
 * SECURITY-CRITICAL: requires independent review (TOTP secret and recovery codes on screen).
 *
 * **Design decisions:**
 * - The shared key and `otpauth://` URI live only in the `setup` mutation result (React memory,
 *   `gcTime: 0`). They are dropped with `setup.reset()` when enrolment finishes or is cancelled.
 *   The QR code is drawn from the URI by `qrcode.react` (SVG, no network); the manual key is
 *   always shown too, for people who cannot scan.
 * - Recovery codes are shown once in `RecoveryCodesDialog`; closing it resets the mutation, so
 *   they are not kept anywhere (T-032 acceptance).
 * - Turning MFA off asks for the password AND a code; a `409 conflict` (production connections
 *   exist, CON-002) is explained with the next step.
 * - Every action is disabled for the demo user with an explanation (`notDemo`).
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { QRCodeSVG } from "qrcode.react";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { toast } from "sonner";
import { z } from "zod";

import { ErrorState } from "@/components/domain/error-state";
import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { PasswordField } from "@/components/domain/password-field";
import { RecoveryCodesDialog } from "@/components/domain/recovery-codes-dialog";
import { SubmitButton } from "@/components/domain/submit-button";
import { TextField } from "@/components/domain/text-field";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Skeleton } from "@/components/ui/skeleton";
import {
  useMfaDisable,
  useMfaEnable,
  useMfaSetup,
  useMfaStatus,
  useRegenerateRecoveryCodes,
} from "@/hooks/api/use-me";
import { useFormProblems } from "@/hooks/use-form-problems";
import { ApiError } from "@/lib/api/problem";
import { mfaCodeSchema, normalizeCode } from "@/lib/auth/schemas";

import { DemoNotice } from "./demo-notice";

type CodeValues = z.infer<typeof mfaCodeSchema>;
const CODE_FIELDS = ["code"] as const;
const CODE_PROPS = {
  label: "Authenticator code",
  hint: "The 6-digit code your authenticator app shows for Headroom.",
  inputMode: "numeric",
  autoComplete: "one-time-code",
  spellCheck: false,
} as const;

function useCodeForm() {
  return useForm<CodeValues>({
    resolver: zodResolver(mfaCodeSchema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { code: "" },
  });
}

/** The key and QR code; confirm with a first code to turn MFA on. */
function Enrolment({
  sharedKey,
  uri,
  onCancel,
  onEnabled,
}: {
  sharedKey: string;
  uri: string;
  onCancel: () => void;
  onEnabled: (codes: readonly string[]) => void;
}) {
  const enable = useMfaEnable();
  const form = useCodeForm();
  const problems = useFormProblems(form, CODE_FIELDS);
  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      const result = await enable.mutateAsync({ code: normalizeCode(values.code) });
      onEnabled(result.recoveryCodes);
    } catch (error) {
      problems.apply(error);
    }
  });
  return (
    <div className="grid gap-4" data-testid="mfa-enrolment">
      <ol className="list-decimal space-y-4 pl-6">
        <li>
          Scan this QR code with an authenticator app, such as Google Authenticator, 1Password or
          Authy.
          <div className="mt-3 inline-block rounded-md bg-white p-3" data-testid="mfa-qr">
            <QRCodeSVG value={uri} size={176} title="QR code for your authenticator app" />
          </div>
        </li>
        <li>
          Can’t scan it? Enter this key in the app instead:
          <p className="mt-2 font-mono text-body break-all" data-testid="mfa-shared-key">
            {sharedKey}
          </p>
        </li>
        <li>Enter the 6-digit code the app shows.</li>
      </ol>
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-4"
        data-testid="mfa-enable-form"
      >
        <TextField
          {...CODE_PROPS}
          {...form.register("code")}
          error={form.formState.errors.code?.message}
        />
        <div className="flex flex-wrap justify-end gap-2 max-md:flex-col-reverse">
          <Button type="button" variant="outline" onClick={onCancel} data-testid="mfa-cancel">
            Cancel
          </Button>
          <SubmitButton pending={enable.isPending} pendingLabel="Checking…">
            Turn on two-step verification
          </SubmitButton>
        </div>
      </form>
    </div>
  );
}

function RegenerateDialog({
  open,
  onOpenChange,
  onCodes,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onCodes: (codes: readonly string[]) => void;
}) {
  const regenerate = useRegenerateRecoveryCodes();
  const form = useCodeForm();
  const problems = useFormProblems(form, CODE_FIELDS);
  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      const result = await regenerate.mutateAsync({ code: normalizeCode(values.code) });
      form.reset();
      onOpenChange(false);
      onCodes(result.recoveryCodes);
    } catch (error) {
      problems.apply(error);
    }
  });
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent data-testid="regenerate-dialog">
        <DialogHeader>
          <DialogTitle>Get new recovery codes</DialogTitle>
          <DialogDescription>
            Your old recovery codes will stop working. Enter a code from your authenticator app to
            continue.
          </DialogDescription>
        </DialogHeader>
        <FormErrorSummary items={problems.items} attempt={problems.attempt} />
        <form
          onSubmit={(event) => {
            void submit(event);
          }}
          noValidate
          className="grid gap-4"
        >
          <TextField
            {...CODE_PROPS}
            {...form.register("code")}
            error={form.formState.errors.code?.message}
          />
          <DialogFooter>
            <SubmitButton pending={regenerate.isPending} pendingLabel="Checking…">
              Get new codes
            </SubmitButton>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}

const disableSchema = z.object({
  password: z.string().min(1, "Enter your password"),
  code: mfaCodeSchema.shape.code,
});

function DisableDialog({
  open,
  onOpenChange,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}) {
  const disable = useMfaDisable();
  const form = useForm<z.infer<typeof disableSchema>>({
    resolver: zodResolver(disableSchema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { password: "", code: "" },
  });
  const problems = useFormProblems(form, ["password", "code"] as const);
  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      await disable.mutateAsync({ password: values.password, code: normalizeCode(values.code) });
      form.reset();
      onOpenChange(false);
      toast.success("Two-step verification is off.");
    } catch (error) {
      if (error instanceof ApiError && error.code === "conflict") {
        problems.report(
          "You can’t turn this off while you have linked production accounts. Disconnect them first.",
        );
      } else if (error instanceof ApiError && error.code === "invalid_credentials") {
        problems.report("Your password or code isn’t right. Check them and try again.");
      } else {
        problems.apply(error);
      }
    }
  });
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent data-testid="disable-dialog">
        <DialogHeader>
          <DialogTitle>Turn off two-step verification?</DialogTitle>
          <DialogDescription>
            Your account will be protected by your password alone. Enter your password and a code
            from your authenticator app to confirm.
          </DialogDescription>
        </DialogHeader>
        <FormErrorSummary items={problems.items} attempt={problems.attempt} />
        <form
          onSubmit={(event) => {
            void submit(event);
          }}
          noValidate
          className="grid gap-4"
        >
          <PasswordField
            label="Password"
            autoComplete="current-password"
            {...form.register("password")}
            error={form.formState.errors.password?.message}
          />
          <TextField
            {...CODE_PROPS}
            {...form.register("code")}
            error={form.formState.errors.code?.message}
          />
          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              onClick={() => {
                onOpenChange(false);
              }}
            >
              Cancel
            </Button>
            <SubmitButton
              variant="destructive"
              pending={disable.isPending}
              pendingLabel="Turning off…"
            >
              Turn off
            </SubmitButton>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}

interface OffProps {
  isDemo: boolean;
  onCodes: (codes: readonly string[]) => void;
  setup: ReturnType<typeof useMfaSetup>;
}

/** MFA is off: the start button, or the enrolment steps once setup has begun. */
function MfaOff({ isDemo, onCodes, setup }: OffProps) {
  if (setup.data !== undefined) {
    return (
      <Enrolment
        sharedKey={setup.data.sharedKey}
        uri={setup.data.authenticatorUri}
        onCancel={() => {
          setup.reset();
        }}
        onEnabled={onCodes}
      />
    );
  }
  return (
    <div>
      <p className="mb-4 text-text-secondary">
        Add a second step to sign-in: a 6-digit code from an authenticator app. It is required
        before you can link real bank accounts.
      </p>
      {setup.isError && (
        <p role="alert" className="mb-3 text-small font-medium text-destructive">
          We couldn’t start setup. Try again in a moment.
        </p>
      )}
      <Button
        disabled={isDemo || setup.isPending}
        onClick={() => {
          setup.mutate();
        }}
        data-testid="mfa-start"
      >
        Set up two-step verification
      </Button>
    </div>
  );
}

interface OnProps {
  isDemo: boolean;
  remaining: number;
  onOpen: (dialog: "regenerate" | "disable") => void;
}

/** MFA is on: how many recovery codes remain, and the two management actions. */
function MfaOn({ isDemo, remaining, onOpen }: OnProps) {
  return (
    <div>
      <p className="mb-4" data-testid="mfa-enabled">
        Two-step verification is on. You have {remaining} recovery{" "}
        {remaining === 1 ? "code" : "codes"} left.
      </p>
      <div className="flex flex-wrap gap-2">
        <Button
          variant="outline"
          disabled={isDemo}
          onClick={() => {
            onOpen("regenerate");
          }}
          data-testid="mfa-regenerate-open"
        >
          Get new recovery codes
        </Button>
        <Button
          variant="destructive"
          disabled={isDemo}
          onClick={() => {
            onOpen("disable");
          }}
          data-testid="mfa-disable-open"
        >
          Turn off
        </Button>
      </div>
    </div>
  );
}

export function MfaSection({ isDemo }: { isDemo: boolean }) {
  const status = useMfaStatus();
  const setup = useMfaSetup();
  const [codes, setCodes] = useState<readonly string[] | null>(null);
  const [dialog, setDialog] = useState<"regenerate" | "disable" | null>(null);

  const closeCodes = () => {
    setCodes(null); // the codes are dropped here; nothing else holds them
    setup.reset();
  };

  return (
    <section aria-labelledby="mfa-title" data-testid="mfa-section">
      <h2 id="mfa-title" className="mb-2 text-heading-md">
        Two-step verification
      </h2>
      {isDemo && <DemoNotice />}
      {status.isPending && <Skeleton className="h-16 w-full" />}
      {status.isError && (
        <ErrorState
          error={status.error}
          onRetry={() => void status.refetch()}
          data-testid="mfa-status-error"
        />
      )}
      {status.isSuccess &&
        (status.data.enabled ? (
          <MfaOn
            isDemo={isDemo}
            remaining={status.data.recoveryCodesRemaining}
            onOpen={setDialog}
          />
        ) : (
          <MfaOff isDemo={isDemo} onCodes={setCodes} setup={setup} />
        ))}
      <RegenerateDialog
        open={dialog === "regenerate"}
        onOpenChange={(open) => {
          setDialog(open ? "regenerate" : null);
        }}
        onCodes={setCodes}
      />
      <DisableDialog
        open={dialog === "disable"}
        onOpenChange={(open) => {
          setDialog(open ? "disable" : null);
        }}
      />
      <RecoveryCodesDialog codes={codes} onClose={closeCodes} />
    </section>
  );
}
