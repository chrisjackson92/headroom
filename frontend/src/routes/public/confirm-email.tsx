/**
 * Landing page of the confirmation link (CON-002 §1 `POST /auth/confirm-email`, T-028).
 *
 * **Design decisions:**
 * - The link carries `userId` and `token`. The page confirms once on arrival (a ref guards React
 *   StrictMode's double effect, because a token can be used only once) and announces the result.
 * - `400 invalid_token` and missing parameters read the same: the link has expired or was
 *   already used, with a way to ask for a new one (resend needs the address, so it is asked for).
 * - Copy never says whether an address is registered (CON-001 §2.5).
 *
 * Route: `PAGES.confirmEmail` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useEffect, useRef } from "react";
import { useForm } from "react-hook-form";
import { Link, useSearchParams } from "react-router";
import type { z } from "zod";

import { ErrorState } from "@/components/domain/error-state";
import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { RESEND_CONFIRMED_MESSAGE } from "@/components/domain/resend-confirmation";
import { StatusMessage } from "@/components/domain/status-message";
import { SubmitButton } from "@/components/domain/submit-button";
import { TextField } from "@/components/domain/text-field";
import { PageHeader } from "@/components/layout/page-header";
import { Button } from "@/components/ui/button";
import { useConfirmEmail, useResendConfirmation } from "@/hooks/api/use-auth";
import { useFormProblems } from "@/hooks/use-form-problems";
import { ApiError } from "@/lib/api/problem";
import { emailOnlySchema } from "@/lib/auth/schemas";

import { PAGES } from "../route-manifest";

const FIELDS = ["email"] as const;
const INVALID_TOKEN = "invalid_token";

function RequestNewLink() {
  const resend = useResendConfirmation();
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
      await resend.mutateAsync({ email: values.email.trim() });
    } catch (error) {
      problems.apply(error);
    }
  });

  return (
    <form
      onSubmit={(event) => {
        void submit(event);
      }}
      noValidate
      className="grid gap-4"
      data-testid="new-link-form"
    >
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <TextField
        label="Email address"
        type="email"
        autoComplete="email"
        hint="We’ll send a new link if this address needs confirming."
        {...form.register("email")}
        error={form.formState.errors.email?.message}
      />
      <StatusMessage
        message={resend.isSuccess ? RESEND_CONFIRMED_MESSAGE : null}
        data-testid="resend-status"
      />
      <div>
        <SubmitButton pending={resend.isPending} pendingLabel="Sending…">
          Send a new link
        </SubmitButton>
      </div>
    </form>
  );
}

function LinkProblem() {
  return (
    <article data-testid="confirm-invalid">
      <PageHeader
        title={PAGES.confirmEmail.title}
        description="This link has expired or was already used. Ask for a new one below."
      />
      <RequestNewLink />
      <p className="mt-6">
        <Link to={PAGES.login.path} className="text-primary underline" data-testid="to-login">
          Go to sign in
        </Link>
      </p>
    </article>
  );
}

function Confirmed() {
  return (
    <article data-testid="confirm-success">
      <PageHeader title={PAGES.confirmEmail.title} />
      <StatusMessage message="Your email address is confirmed. You can sign in now." />
      <Button asChild data-testid="to-login">
        <Link to={PAGES.login.path}>Sign in</Link>
      </Button>
    </article>
  );
}

function ConfirmWithToken({ userId, token }: { userId: string; token: string }) {
  const { mutate, isSuccess, isError, error, reset } = useConfirmEmail();
  const started = useRef(false);

  useEffect(() => {
    if (started.current) return;
    started.current = true;
    mutate({ userId, token });
  }, [userId, token, mutate]);

  if (isSuccess) return <Confirmed />;
  if (isError && error instanceof ApiError && error.code === INVALID_TOKEN) return <LinkProblem />;
  if (isError) {
    return (
      <article>
        <PageHeader title={PAGES.confirmEmail.title} />
        <ErrorState
          error={error}
          onRetry={() => {
            reset();
            mutate({ userId, token });
          }}
          data-testid="confirm-error"
        />
      </article>
    );
  }
  return (
    <article aria-busy="true" data-testid="confirm-pending">
      <PageHeader title={PAGES.confirmEmail.title} description="Confirming your email address…" />
    </article>
  );
}

export function Component() {
  const [params] = useSearchParams();
  const userId = params.get("userId") ?? "";
  const token = params.get("token") ?? "";
  if (userId === "" || token === "") return <LinkProblem />;
  return <ConfirmWithToken userId={userId} token={token} />;
}
