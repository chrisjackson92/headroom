/**
 * Sign in (CON-001 §2.3, §2.4, §6; CON-002 §1 `POST /auth/login`; T-029).
 *
 * SECURITY-CRITICAL: requires independent review (credential entry, `returnTo` redirect).
 *
 * **Design decisions:**
 * - Success is handled by the session itself: `startSession` stores the user, and this page (which
 *   redirects signed-in visitors) sends them to `safeReturnTo(returnTo)`. There is exactly one
 *   redirect path, and it only ever goes to a same-origin relative path.
 * - `mfaRequired` goes to `/login/mfa`, carrying the validated `returnTo` along.
 * - A wrong password, an unknown address and a locked account all arrive as the same
 *   `401 invalid_credentials` (CON-001 §2.4), so the page never says which. After three failures
 *   in this tab it adds the generic lockout hint.
 * - `403 email_unconfirmed` (only after a correct password) offers to send a new link.
 * - `429` states the server's `Retry-After` window and disables the button for that long.
 * - `autocomplete`: `username` and `current-password`, so password managers work (WCAG 3.3.8).
 *
 * Route: `PAGES.login` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, Navigate, useNavigate, useSearchParams } from "react-router";
import type { z } from "zod";

import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { PasswordField } from "@/components/domain/password-field";
import { ResendConfirmation } from "@/components/domain/resend-confirmation";
import { StatusMessage } from "@/components/domain/status-message";
import { SubmitButton } from "@/components/domain/submit-button";
import { TextField } from "@/components/domain/text-field";
import { PageHeader } from "@/components/layout/page-header";
import { useLogin } from "@/hooks/api/use-auth";
import { useAuth } from "@/hooks/use-auth";
import { useCountdown } from "@/hooks/use-countdown";
import { useFormProblems } from "@/hooks/use-form-problems";
import { actionErrorMessage } from "@/lib/api/error-messages";
import { ApiError } from "@/lib/api/problem";
import { type LoginNotice, parseLoginNotice } from "@/lib/auth/auth-context";
import {
  recordFailedLogin,
  resetFailedLogins,
  shouldShowLockoutHint,
} from "@/lib/auth/failed-logins";
import { RETURN_TO_PARAM, safeReturnTo } from "@/lib/auth/return-to";
import { loginSchema } from "@/lib/auth/schemas";

import { PAGES } from "../route-manifest";

type LoginValues = z.infer<typeof loginSchema>;
const FIELDS = ["email", "password"] as const;

export const BAD_CREDENTIALS_MESSAGE = "Check your email address and password, then try again.";
export const UNCONFIRMED_MESSAGE = "You need to confirm your email address before you can sign in.";
export const LOCKOUT_HINT =
  "Too many failed attempts can temporarily lock an account. Check your email or reset your password.";

const NOTICES: Readonly<Record<LoginNotice, string>> = {
  "session-ended": "Your session ended. Sign in again to continue.",
  idle: "You were signed out because you were inactive for a while. Sign in to continue.",
  "signed-out": "You’ve signed out.",
  "revoked-all": "You’ve been signed out on every device. Sign in again to continue.",
  "account-deleted": "Your account and its data have been deleted.",
  "password-reset": "Your password has been changed. Sign in with your new password.",
};

/** What the page shows after a failed attempt. */
interface Failure {
  message: string;
  showHint: boolean;
  unconfirmedEmail: string | null;
  /** Seconds to keep the button disabled (from `Retry-After`), 0 for none. */
  waitSeconds: number;
}

const NO_FAILURE_EXTRAS = { showHint: false, unconfirmedEmail: null, waitSeconds: 0 } as const;

/** Turns a failed sign-in into what the page shows. Counts the failure for the lockout hint. */
export function describeLoginFailure(error: unknown, email: string): Failure {
  if (error instanceof ApiError && error.code === "invalid_credentials") {
    return {
      ...NO_FAILURE_EXTRAS,
      message: BAD_CREDENTIALS_MESSAGE,
      showHint: shouldShowLockoutHint(recordFailedLogin()),
    };
  }
  if (error instanceof ApiError && error.code === "email_unconfirmed") {
    return { ...NO_FAILURE_EXTRAS, message: UNCONFIRMED_MESSAGE, unconfirmedEmail: email };
  }
  const waitSeconds =
    error instanceof ApiError && error.code === "rate_limited" ? (error.retryAfterSeconds ?? 0) : 0;
  return { ...NO_FAILURE_EXTRAS, message: actionErrorMessage(error), waitSeconds };
}

/** The validated destination, and the query string that carries it to the MFA step. */
function useReturnTo(): { destination: string; carry: string } {
  const [params] = useSearchParams();
  const raw = params.get(RETURN_TO_PARAM);
  const destination = safeReturnTo(raw);
  const carry = raw === null ? "" : `?${RETURN_TO_PARAM}=${encodeURIComponent(destination)}`;
  return { destination, carry };
}

function LoginForm({ carry, notice }: { carry: string; notice: LoginNotice | null }) {
  const navigate = useNavigate();
  const login = useLogin();
  const wait = useCountdown();
  const [extras, setExtras] =
    useState<Pick<Failure, "showHint" | "unconfirmedEmail">>(NO_FAILURE_EXTRAS);
  const form = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { email: "", password: "" },
  });
  const problems = useFormProblems(form, FIELDS);
  const { errors } = form.formState;

  const submit = form.handleSubmit(async (values) => {
    const email = values.email.trim();
    problems.reset();
    setExtras(NO_FAILURE_EXTRAS);
    try {
      const result = await login.mutateAsync({ email, password: values.password });
      resetFailedLogins();
      if (result.status === "mfaRequired") void navigate(`${PAGES.loginMfa.path}${carry}`);
    } catch (error) {
      const failure = describeLoginFailure(error, email);
      problems.report(failure.message);
      setExtras({ showHint: failure.showHint, unconfirmedEmail: failure.unconfirmedEmail });
      wait.start(failure.waitSeconds);
    }
  });

  return (
    <article>
      <PageHeader title={PAGES.login.title} hasError={problems.hasErrors} />
      <StatusMessage
        message={notice === null ? null : NOTICES[notice]}
        data-testid="login-notice"
      />
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      {extras.unconfirmedEmail !== null && (
        <div className="mb-6" data-testid="unconfirmed-help">
          <p className="mb-3">We sent a link when you registered. Open it, or ask for a new one.</p>
          <ResendConfirmation email={extras.unconfirmedEmail} />
        </div>
      )}
      {extras.showHint && (
        <p className="mb-6 rounded-md border p-4" data-testid="lockout-hint">
          {LOCKOUT_HINT}{" "}
          <Link to={PAGES.forgotPassword.path} className="text-primary underline">
            Reset your password
          </Link>
        </p>
      )}
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-6"
        data-testid="login-form"
      >
        <TextField
          label="Email address"
          type="email"
          autoComplete="username"
          spellCheck={false}
          {...form.register("email")}
          error={errors.email?.message}
        />
        <PasswordField
          label="Password"
          autoComplete="current-password"
          {...form.register("password")}
          error={errors.password?.message}
        />
        <div className="flex items-center justify-between gap-4 max-md:flex-col-reverse max-md:items-stretch">
          <Link
            to={PAGES.forgotPassword.path}
            className="text-small text-primary underline"
            data-testid="to-forgot-password"
          >
            Forgot your password?
          </Link>
          <SubmitButton
            pending={login.isPending}
            pendingLabel="Signing in…"
            disabled={wait.isRunning}
          >
            Sign in
          </SubmitButton>
        </div>
      </form>
      <p className="mt-6 text-small">
        New to Headroom?{" "}
        <Link to={PAGES.register.path} className="text-primary underline" data-testid="to-register">
          Create an account
        </Link>
      </p>
    </article>
  );
}

export function Component() {
  const { me } = useAuth();
  const [params] = useSearchParams();
  const { destination, carry } = useReturnTo();
  const notice = parseLoginNotice(params.get("notice"));
  if (me !== null) return <Navigate to={destination} replace />;
  return <LoginForm carry={carry} notice={notice} />;
}
