/**
 * Register, then "Check your email" (CON-002 §1 `POST /auth/register`, CON-001 §2.5, T-028).
 *
 * **Design decisions:**
 * - The API always answers 202 with the same body, whether or not the address is registered.
 *   The "Check your email" copy is therefore the same in every case and never says "created" or
 *   "already exists" (no account enumeration).
 * - The password hint is shown before the user types (GOV.UK); a breached or too-short password
 *   comes back as a 422 on `password` and appears inline and in the error summary.
 * - The check-your-email view replaces the form on the same URL and moves focus to its heading.
 * - The address and password live in memory only.
 *
 * Route: `PAGES.register` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, Navigate } from "react-router";
import type { z } from "zod";

import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { PasswordField } from "@/components/domain/password-field";
import { ResendConfirmation } from "@/components/domain/resend-confirmation";
import { SubmitButton } from "@/components/domain/submit-button";
import { TextField } from "@/components/domain/text-field";
import { TimeZoneField } from "@/components/domain/time-zone-field";
import { PageHeader } from "@/components/layout/page-header";
import { useRegister } from "@/hooks/api/use-auth";
import { useAuth } from "@/hooks/use-auth";
import { useFocusHeading } from "@/hooks/use-focus-heading";
import { useFormProblems } from "@/hooks/use-form-problems";
import { PASSWORD_HINT, registerSchema } from "@/lib/auth/schemas";
import { detectTimeZone } from "@/lib/time-zones";

import { PAGES } from "../route-manifest";

type RegisterValues = z.infer<typeof registerSchema>;
const FIELDS = ["displayName", "email", "password", "timeZone"] as const;

function CheckYourEmail({ email }: { email: string }) {
  useFocusHeading();
  return (
    <article data-testid="check-your-email">
      <PageHeader
        title="Check your email"
        description={`We’ve sent an email to ${email}. Open the link in it to confirm your address, then sign in.`}
      />
      <p className="mb-6 text-text-secondary">
        It can take a few minutes to arrive. Look in your spam folder too.
      </p>
      <h2 className="mb-3 text-heading-md">Didn’t get it?</h2>
      <ResendConfirmation email={email} />
      <p className="mt-6">
        <Link to={PAGES.login.path} className="text-primary underline" data-testid="to-login">
          Go to sign in
        </Link>
      </p>
    </article>
  );
}

function RegisterForm({ onDone }: { onDone: (email: string) => void }) {
  const register = useRegister();
  const form = useForm<RegisterValues>({
    resolver: zodResolver(registerSchema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { displayName: "", email: "", password: "", timeZone: detectTimeZone() },
  });
  const problems = useFormProblems(form, FIELDS);
  const { errors } = form.formState;

  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      await register.mutateAsync({ ...values, email: values.email.trim() });
      onDone(values.email.trim());
    } catch (error) {
      problems.apply(error);
    }
  });

  return (
    <article>
      <PageHeader
        title={PAGES.register.title}
        description="It takes a minute. We’ll email you a link to confirm your address."
        hasError={problems.hasErrors}
      />
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-6"
        data-testid="register-form"
      >
        <TextField
          label="Your name"
          autoComplete="name"
          {...form.register("displayName")}
          error={errors.displayName?.message}
        />
        <TextField
          label="Email address"
          type="email"
          autoComplete="email"
          spellCheck={false}
          {...form.register("email")}
          error={errors.email?.message}
        />
        <PasswordField
          label="Password"
          hint={PASSWORD_HINT}
          autoComplete="new-password"
          {...form.register("password")}
          error={errors.password?.message}
        />
        <TimeZoneField {...form.register("timeZone")} error={errors.timeZone?.message} />
        <div className="flex items-center justify-between gap-4 max-md:flex-col-reverse max-md:items-stretch">
          <p className="text-small">
            Already have an account?{" "}
            <Link to={PAGES.login.path} className="text-primary underline" data-testid="to-login">
              Sign in
            </Link>
          </p>
          <SubmitButton pending={register.isPending} pendingLabel="Creating account…">
            Create account
          </SubmitButton>
        </div>
      </form>
    </article>
  );
}

export function Component() {
  const { me } = useAuth();
  const [submittedEmail, setSubmittedEmail] = useState<string | null>(null);
  if (me !== null) return <Navigate to={PAGES.dashboard.path} replace />;
  if (submittedEmail !== null) return <CheckYourEmail email={submittedEmail} />;
  return <RegisterForm onDone={setSubmittedEmail} />;
}
