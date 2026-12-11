/**
 * Choose a new password from the emailed link (CON-002 §1 `POST /auth/reset-password`, T-030).
 *
 * **Design decisions:**
 * - The link carries `email` and `token`; they are read from the URL for the request and are not
 *   stored. The new password lives only in the form's memory.
 * - `400 invalid_token`, and a link with missing parameters, both read "This link has expired or
 *   was already used" with a way to request a new one.
 * - Success goes to `/login?notice=password-reset`: the sign-in page announces the result with a
 *   live region (WCAG 4.1.3). A successful reset also clears any lockout (CON-001 §2.4).
 * - 422 (too short or breached) is shown inline and in the error summary.
 *
 * Route: `PAGES.resetPassword` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, useNavigate, useSearchParams } from "react-router";
import type { z } from "zod";

import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { PasswordField } from "@/components/domain/password-field";
import { SubmitButton } from "@/components/domain/submit-button";
import { PageHeader } from "@/components/layout/page-header";
import { Button } from "@/components/ui/button";
import { useResetPassword } from "@/hooks/api/use-auth";
import { useFormProblems } from "@/hooks/use-form-problems";
import { ApiError } from "@/lib/api/problem";
import { PASSWORD_HINT, resetPasswordSchema } from "@/lib/auth/schemas";

import { PAGES } from "../route-manifest";

const FIELDS = ["newPassword"] as const;

function ExpiredLink() {
  return (
    <article data-testid="reset-invalid">
      <PageHeader
        title={PAGES.resetPassword.title}
        description="This link has expired or was already used. Ask for a new one."
      />
      <Button asChild data-testid="request-new-link">
        <Link to={PAGES.forgotPassword.path}>Request a new link</Link>
      </Button>
    </article>
  );
}

function ResetForm({ email, token }: { email: string; token: string }) {
  const navigate = useNavigate();
  const reset = useResetPassword();
  const [expired, setExpired] = useState(false);
  const form = useForm<z.infer<typeof resetPasswordSchema>>({
    resolver: zodResolver(resetPasswordSchema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { newPassword: "" },
  });
  const problems = useFormProblems(form, FIELDS);

  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      await reset.mutateAsync({ email, token, newPassword: values.newPassword });
      void navigate(`${PAGES.login.path}?notice=password-reset`, { replace: true });
    } catch (error) {
      if (error instanceof ApiError && error.code === "invalid_token") setExpired(true);
      else problems.apply(error);
    }
  });

  if (expired) return <ExpiredLink />;
  return (
    <article>
      <PageHeader
        title={PAGES.resetPassword.title}
        description={`For ${email}.`}
        hasError={problems.hasErrors}
      />
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-6"
        data-testid="reset-form"
      >
        <PasswordField
          label="New password"
          hint={PASSWORD_HINT}
          autoComplete="new-password"
          {...form.register("newPassword")}
          error={form.formState.errors.newPassword?.message}
        />
        <div className="flex justify-end max-md:justify-stretch">
          <SubmitButton pending={reset.isPending} pendingLabel="Saving…">
            Save new password
          </SubmitButton>
        </div>
      </form>
    </article>
  );
}

export function Component() {
  const [params] = useSearchParams();
  const email = params.get("email") ?? "";
  const token = params.get("token") ?? "";
  if (email === "" || token === "") return <ExpiredLink />;
  return <ResetForm email={email} token={token} />;
}
