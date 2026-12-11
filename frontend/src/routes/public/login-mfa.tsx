/**
 * Second sign-in step: authenticator code or recovery code (CON-001 §2.3,
 * CON-002 §1 `POST /auth/login/mfa`; T-029).
 *
 * SECURITY-CRITICAL: requires independent review (second-factor entry, `returnTo` redirect).
 *
 * **Design decisions:**
 * - Exactly one of `code` or `recoveryCode` is sent (CON-002). A toggle switches between the two
 *   one-field forms; the typed value is never stored anywhere but the form's memory.
 * - A wrong code is `401 invalid_credentials` (failed codes count toward lockout, CON-001 §2.4).
 *   The copy also covers an expired 5-minute window and links back to the first step.
 * - `autocomplete="one-time-code"` and `inputmode="numeric"` for the code (WCAG 3.3.8); paste works.
 * - A signed-in visitor is sent to `safeReturnTo(returnTo)`: the same single, validated redirect
 *   path as the first step.
 *
 * Route: `PAGES.loginMfa` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, Navigate, useSearchParams } from "react-router";
import type { z } from "zod";

import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { SubmitButton } from "@/components/domain/submit-button";
import { TextField } from "@/components/domain/text-field";
import { PageHeader } from "@/components/layout/page-header";
import { Button } from "@/components/ui/button";
import { useLoginMfa } from "@/hooks/api/use-auth";
import { useAuth } from "@/hooks/use-auth";
import { useCountdown } from "@/hooks/use-countdown";
import { useFormProblems } from "@/hooks/use-form-problems";
import { actionErrorMessage } from "@/lib/api/error-messages";
import { ApiError } from "@/lib/api/problem";
import { resetFailedLogins } from "@/lib/auth/failed-logins";
import { RETURN_TO_PARAM, safeReturnTo } from "@/lib/auth/return-to";
import { mfaCodeSchema, normalizeCode, recoveryCodeSchema } from "@/lib/auth/schemas";

import { PAGES } from "../route-manifest";

export const WRONG_CODE_MESSAGE =
  "That code isn’t right, or it has expired. Check it and try again. If you started signing in more than 5 minutes ago, go back and sign in again.";

type Mode = "code" | "recovery";

/** The message for a failed second step; `429` carries the server's retry window. */
export function describeMfaFailure(error: unknown): string {
  return error instanceof ApiError && error.code === "invalid_credentials"
    ? WRONG_CODE_MESSAGE
    : actionErrorMessage(error);
}

interface StepProps {
  onSwitch: () => void;
}

/** Shared submit plumbing for both forms. */
function useMfaSubmit<T extends { code: string } | { recoveryCode: string }>(
  form: ReturnType<typeof useForm<T>>,
  send: (values: T) => Promise<unknown>,
) {
  const wait = useCountdown();
  const problems = useFormProblems(form, []);
  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      await send(values);
      resetFailedLogins();
    } catch (error) {
      problems.report(describeMfaFailure(error));
      if (error instanceof ApiError && error.code === "rate_limited") {
        wait.start(error.retryAfterSeconds ?? 0);
      }
    }
  });
  return { problems, wait, submit };
}

function CodeStep({ onSwitch }: StepProps) {
  const mfa = useLoginMfa();
  const form = useForm<z.infer<typeof mfaCodeSchema>>({
    resolver: zodResolver(mfaCodeSchema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { code: "" },
  });
  const { problems, wait, submit } = useMfaSubmit(form, (values) =>
    mfa.mutateAsync({ code: normalizeCode(values.code) }),
  );
  return (
    <>
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-6"
        data-testid="mfa-code-form"
      >
        <TextField
          label="Authenticator code"
          hint="Open your authenticator app and enter the 6-digit code for Headroom."
          inputMode="numeric"
          autoComplete="one-time-code"
          spellCheck={false}
          {...form.register("code")}
          error={form.formState.errors.code?.message}
        />
        <Actions
          pending={mfa.isPending}
          disabled={wait.isRunning}
          switchLabel="Use a recovery code instead"
          onSwitch={onSwitch}
        />
      </form>
    </>
  );
}

function RecoveryStep({ onSwitch }: StepProps) {
  const mfa = useLoginMfa();
  const form = useForm<z.infer<typeof recoveryCodeSchema>>({
    resolver: zodResolver(recoveryCodeSchema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { recoveryCode: "" },
  });
  const { problems, wait, submit } = useMfaSubmit(form, (values) =>
    mfa.mutateAsync({ recoveryCode: values.recoveryCode.trim() }),
  );
  return (
    <>
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-6"
        data-testid="mfa-recovery-form"
      >
        <TextField
          label="Recovery code"
          hint="Each recovery code works once. Use one you saved when you turned on two-step verification."
          autoComplete="off"
          autoCapitalize="none"
          spellCheck={false}
          {...form.register("recoveryCode")}
          error={form.formState.errors.recoveryCode?.message}
        />
        <Actions
          pending={mfa.isPending}
          disabled={wait.isRunning}
          switchLabel="Use an authenticator code instead"
          onSwitch={onSwitch}
        />
      </form>
    </>
  );
}

interface ActionsProps extends StepProps {
  pending: boolean;
  disabled: boolean;
  switchLabel: string;
}

function Actions({ pending, disabled, switchLabel, onSwitch }: ActionsProps) {
  return (
    <div className="flex items-center justify-between gap-4 max-md:flex-col-reverse max-md:items-stretch">
      <Button
        type="button"
        variant="link"
        className="h-auto justify-start px-0 max-md:min-h-11"
        onClick={onSwitch}
        data-testid="mfa-switch"
      >
        {switchLabel}
      </Button>
      <SubmitButton pending={pending} pendingLabel="Checking…" disabled={disabled}>
        Continue
      </SubmitButton>
    </div>
  );
}

export function Component() {
  const { me } = useAuth();
  const [params] = useSearchParams();
  const [mode, setMode] = useState<Mode>("code");
  if (me !== null) return <Navigate to={safeReturnTo(params.get(RETURN_TO_PARAM))} replace />;
  const back = params.get(RETURN_TO_PARAM);
  const backTo =
    back === null
      ? PAGES.login.path
      : `${PAGES.login.path}?${RETURN_TO_PARAM}=${encodeURIComponent(safeReturnTo(back))}`;
  return (
    <article>
      <PageHeader
        title={PAGES.loginMfa.title}
        description="Two-step verification keeps your account safe."
      />
      {mode === "code" ? (
        <CodeStep
          onSwitch={() => {
            setMode("recovery");
          }}
        />
      ) : (
        <RecoveryStep
          onSwitch={() => {
            setMode("code");
          }}
        />
      )}
      <p className="mt-6 text-small">
        <Link to={backTo} className="text-primary underline" data-testid="mfa-back">
          Back to sign in
        </Link>
      </p>
    </article>
  );
}
