/**
 * Delete account: the danger zone of Settings › Security (CON-002 §2 `DELETE /api/me`, T-048).
 *
 * SECURITY-CRITICAL: requires independent review (irreversible action; password and code in
 * memory; ends the session).
 *
 * **Design decisions:**
 * - The consequences are written out before anything can be clicked (BLU-006 §14 #5): what is
 *   deleted, that linked accounts are disconnected at the bank, and that it can't be undone.
 * - Three things must be true before the final button enables: the password is entered, the
 *   authenticator code is entered (only when the account has two-step verification), and the
 *   word DELETE is typed. The button is disabled until then, and the server checks the
 *   password and code again.
 * - The dialog's primary action is the destructive one, named for what it does ("Delete my
 *   account permanently"); Cancel is first in tab order and Escape closes the dialog.
 * - `401 invalid_credentials` means the password or code is wrong. It does not end the session
 *   (the API client checks the code), so the message appears in the form.
 * - On 204 the session is already gone server-side: the client session and every cached query are
 *   dropped (`account-deleted`), and the route guard sends the user to the landing page, not
 *   to sign-in. Passwords and codes are only ever in form memory.
 * - Demo users see the section disabled, with the usual explanation (`notDemo`).
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useMemo, useState } from "react";
import { useForm, useWatch } from "react-hook-form";
import { toast } from "sonner";
import { z } from "zod";

import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { PasswordField } from "@/components/domain/password-field";
import { SubmitButton } from "@/components/domain/submit-button";
import { TextField } from "@/components/domain/text-field";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";
import { useDeleteAccount } from "@/hooks/api/use-me";
import { useAuth } from "@/hooks/use-auth";
import { useFormProblems } from "@/hooks/use-form-problems";
import { ApiError } from "@/lib/api/problem";
import { MFA_CODE_LENGTH, normalizeCode } from "@/lib/auth/schemas";

import { DemoNotice } from "./demo-notice";

/** The word the user types to confirm. */
export const CONFIRM_WORD = "DELETE";

const CODE_PATTERN = new RegExp(`^\\d{${String(MFA_CODE_LENGTH)}}$`);

function buildSchema(needsCode: boolean) {
  return z.object({
    password: z.string().min(1, "Enter your password"),
    code: needsCode
      ? z
          .string()
          .min(1, "Enter the 6-digit code from your authenticator app")
          .refine((value) => CODE_PATTERN.test(normalizeCode(value)), "The code must be 6 digits")
      : z.string(),
    confirmation: z
      .string()
      .refine((value) => value.trim() === CONFIRM_WORD, `Type ${CONFIRM_WORD} to confirm`),
  });
}

interface Entered {
  password?: string | undefined;
  code?: string | undefined;
  confirmation?: string | undefined;
}

/** Everything the user must do is done (the server checks the password and code again). */
function isReady(entered: Entered, needsCode: boolean): boolean {
  const hasPassword = (entered.password ?? "") !== "";
  const hasCode = !needsCode || (entered.code ?? "") !== "";
  return hasPassword && hasCode && (entered.confirmation ?? "").trim() === CONFIRM_WORD;
}

/** What a 401 means here: the password (or code) is wrong; the session is still fine. */
function rejectionMessage(needsCode: boolean): string {
  return needsCode
    ? "Your password or code isn’t right. Check both and try again."
    : "Your password isn’t right. Check it and try again.";
}
type Values = z.infer<ReturnType<typeof buildSchema>>;
const FIELDS = ["password", "code", "confirmation"] as const;

const CONSEQUENCES = [
  "Your accounts, transactions, budgets, goals and rules are deleted for good.",
  "Linked banks and cards are disconnected, and Headroom stops importing from them.",
  "You are signed out on every device.",
  "We can’t bring any of it back, and there is no undo.",
] as const;

function DeleteForm({ needsCode, onDeleted }: { needsCode: boolean; onDeleted: () => void }) {
  const remove = useDeleteAccount();
  const schema = useMemo(() => buildSchema(needsCode), [needsCode]);
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { password: "", code: "", confirmation: "" },
  });
  const problems = useFormProblems(form, FIELDS);
  const { errors } = form.formState;
  const watched = useWatch({ control: form.control });
  const ready = isReady(watched, needsCode);

  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    try {
      await remove.mutateAsync({
        password: values.password,
        ...(needsCode ? { code: normalizeCode(values.code) } : {}),
      });
      onDeleted();
    } catch (error) {
      if (error instanceof ApiError && error.code === "invalid_credentials") {
        problems.report(rejectionMessage(needsCode));
      } else {
        problems.apply(error);
      }
    }
  });

  return (
    <form
      onSubmit={(event) => {
        void submit(event);
      }}
      noValidate
      className="grid gap-5"
      data-testid="delete-account-form"
    >
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <PasswordField
        label="Your password"
        autoComplete="current-password"
        {...form.register("password")}
        error={errors.password?.message}
      />
      {needsCode && (
        <TextField
          label="Authenticator code"
          hint="The 6-digit code your authenticator app shows for Headroom."
          inputMode="numeric"
          autoComplete="one-time-code"
          spellCheck={false}
          {...form.register("code")}
          error={errors.code?.message}
        />
      )}
      <TextField
        label={`Type ${CONFIRM_WORD} to confirm`}
        autoComplete="off"
        autoCapitalize="characters"
        spellCheck={false}
        {...form.register("confirmation")}
        error={errors.confirmation?.message}
      />
      <DialogFooter>
        <DialogClose asChild>
          <Button variant="outline" type="button">
            Cancel
          </Button>
        </DialogClose>
        <SubmitButton
          variant="destructive"
          pending={remove.isPending}
          pendingLabel="Deleting…"
          disabled={!ready}
          data-testid="delete-account-confirm"
        >
          Delete my account permanently
        </SubmitButton>
      </DialogFooter>
    </form>
  );
}

export function DeleteAccount({ isDemo }: { isDemo: boolean }) {
  const { me, endSessionWith } = useAuth();
  const [open, setOpen] = useState(false);

  const onDeleted = () => {
    setOpen(false);
    toast.success("Your account and its data have been deleted.");
    endSessionWith("account-deleted");
  };

  return (
    <section
      aria-labelledby="delete-account-title"
      className="grid gap-4 rounded-lg border border-destructive p-4 md:p-6"
      data-testid="delete-account"
    >
      <h2 id="delete-account-title" className="text-heading-md">
        Delete account
      </h2>
      {isDemo && <DemoNotice />}
      <p>Deleting your account removes everything you’ve put into Headroom. This is permanent.</p>
      <ul className="list-disc space-y-1 pl-6 text-pretty text-text-secondary">
        {CONSEQUENCES.map((line) => (
          <li key={line}>{line}</li>
        ))}
      </ul>
      <Dialog open={open} onOpenChange={setOpen}>
        <div>
          <DialogTrigger asChild>
            <Button variant="destructive" disabled={isDemo} data-testid="delete-account-open">
              Delete my account…
            </Button>
          </DialogTrigger>
        </div>
        <DialogContent data-testid="delete-account-dialog">
          <DialogHeader>
            <DialogTitle>Delete your account permanently?</DialogTitle>
            <DialogDescription>
              This can’t be undone. Enter your password
              {me?.mfaEnabled === true ? ", an authenticator code" : ""} and type {CONFIRM_WORD} to
              confirm.
            </DialogDescription>
          </DialogHeader>
          <DeleteForm needsCode={me?.mfaEnabled === true} onDeleted={onDeleted} />
        </DialogContent>
      </Dialog>
    </section>
  );
}
