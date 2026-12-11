/**
 * Ask for a password-reset link (CON-002 §1 `POST /auth/forgot-password`, T-030).
 *
 * **Design decisions:**
 * - The API always answers 202, and the page always shows the same confirmation, so nobody can
 *   use it to find out which addresses have accounts (CON-001 §2.5). The wording is the same
 *   whether or not an email was actually sent.
 * - The confirmation replaces the form on the same URL and takes focus.
 * - A `429` shows the server's retry window inline (the form stays so the user can try again).
 *
 * Route: `PAGES.forgotPassword` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link } from "react-router";
import type { z } from "zod";

import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { SubmitButton } from "@/components/domain/submit-button";
import { TextField } from "@/components/domain/text-field";
import { PageHeader } from "@/components/layout/page-header";
import { useForgotPassword } from "@/hooks/api/use-auth";
import { useFocusHeading } from "@/hooks/use-focus-heading";
import { useFormProblems } from "@/hooks/use-form-problems";
import { emailOnlySchema } from "@/lib/auth/schemas";

import { PAGES } from "../route-manifest";

const FIELDS = ["email"] as const;

/** Identical for every address (no account enumeration). */
export const FORGOT_CONFIRMATION =
  "If there’s an account for that address, we’ve sent a link to reset the password. It can take a few minutes to arrive.";

function Sent() {
  useFocusHeading();
  return (
    <article data-testid="forgot-sent">
      <PageHeader title="Check your email" description={FORGOT_CONFIRMATION} />
      <p className="text-text-secondary">Look in your spam folder too.</p>
      <p className="mt-6">
        <Link to={PAGES.login.path} className="text-primary underline" data-testid="to-login">
          Back to sign in
        </Link>
      </p>
    </article>
  );
}

export function Component() {
  const forgot = useForgotPassword();
  const [sent, setSent] = useState(false);
  const form = useForm<z.infer<typeof emailOnlySchema>>({
    resolver: zodResolver(emailOnlySchema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { email: "" },
  });
  const problems = useFormProblems(form, FIELDS);

  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      await forgot.mutateAsync({ email: values.email.trim() });
      setSent(true);
    } catch (error) {
      problems.apply(error);
    }
  });

  if (sent) return <Sent />;
  return (
    <article>
      <PageHeader
        title={PAGES.forgotPassword.title}
        description="Enter your email address and we’ll send you a link to choose a new password."
        hasError={problems.hasErrors}
      />
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-6"
        data-testid="forgot-form"
      >
        <TextField
          label="Email address"
          type="email"
          autoComplete="email"
          spellCheck={false}
          {...form.register("email")}
          error={form.formState.errors.email?.message}
        />
        <div className="flex items-center justify-between gap-4 max-md:flex-col-reverse max-md:items-stretch">
          <Link to={PAGES.login.path} className="text-small text-primary underline">
            Back to sign in
          </Link>
          <SubmitButton pending={forgot.isPending} pendingLabel="Sending…">
            Send reset link
          </SubmitButton>
        </div>
      </form>
    </article>
  );
}
