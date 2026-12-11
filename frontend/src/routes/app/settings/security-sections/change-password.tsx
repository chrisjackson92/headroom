/**
 * Change password (CON-002 §2 `POST /api/me/change-password`, T-032).
 *
 * **Design decisions:**
 * - A wrong current password is `401 invalid_credentials`. The API client does NOT treat that as
 *   an ended session (it checks the Problem `code`), so the user stays signed in and the message
 *   appears under "Current password".
 * - Success revokes the OTHER sessions server-side (CON-002); this one continues.
 * - Passwords are only in form memory and are cleared after success.
 * - Demo users see the form disabled with an explanation (`notDemo`).
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { toast } from "sonner";
import { z } from "zod";

import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { PasswordField } from "@/components/domain/password-field";
import { SubmitButton } from "@/components/domain/submit-button";
import { useChangePassword } from "@/hooks/api/use-me";
import { useFormProblems } from "@/hooks/use-form-problems";
import { ApiError } from "@/lib/api/problem";
import { newPasswordSchema, PASSWORD_HINT } from "@/lib/auth/schemas";

import { DemoNotice } from "./demo-notice";

const schema = z.object({
  currentPassword: z.string().min(1, "Enter your current password"),
  newPassword: newPasswordSchema,
});
type Values = z.infer<typeof schema>;
const FIELDS = ["currentPassword", "newPassword"] as const;

export function ChangePassword({ isDemo }: { isDemo: boolean }) {
  const change = useChangePassword();
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { currentPassword: "", newPassword: "" },
  });
  const problems = useFormProblems(form, FIELDS);
  const { errors } = form.formState;

  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      await change.mutateAsync(values);
      form.reset();
      toast.success("Password changed. Your other devices have been signed out.");
    } catch (error) {
      if (error instanceof ApiError && error.code === "invalid_credentials") {
        form.setError("currentPassword", {
          type: "server",
          message: "Your current password isn’t right. Check it and try again.",
        });
      } else {
        problems.apply(error);
      }
    }
  });

  return (
    <section aria-labelledby="change-password-title" data-testid="change-password">
      <h2 id="change-password-title" className="mb-2 text-heading-md">
        Password
      </h2>
      {isDemo && <DemoNotice />}
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-6"
        data-testid="change-password-form"
      >
        <fieldset disabled={isDemo} className="grid gap-6">
          <legend className="sr-only">Change your password</legend>
          <PasswordField
            label="Current password"
            autoComplete="current-password"
            {...form.register("currentPassword")}
            error={errors.currentPassword?.message}
          />
          <PasswordField
            label="New password"
            hint={PASSWORD_HINT}
            autoComplete="new-password"
            {...form.register("newPassword")}
            error={errors.newPassword?.message}
          />
        </fieldset>
        <div className="flex justify-end max-md:justify-stretch">
          <SubmitButton pending={change.isPending} pendingLabel="Saving…" disabled={isDemo}>
            Change password
          </SubmitButton>
        </div>
      </form>
    </section>
  );
}
