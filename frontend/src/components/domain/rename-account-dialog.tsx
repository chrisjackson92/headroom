/**
 * Rename an account (CON-002 §4 `PATCH /api/accounts/{id}`, T-046).
 *
 * **Design decisions:**
 * - The name is the only field here; the other settings are checkboxes in `AccountRow`.
 * - Client check: not blank. Anything else (length, characters) is the server's call and comes
 *   back as a 422 on the `name` field, shown under the input and in the error summary.
 * - The form mounts only while the dialog is open, so its input id never collides with another
 *   row's dialog.
 *
 * Used by: `AccountRow`.
 *
 * @example
 * ```tsx
 * <RenameAccountDialog account={account} onRename={(name) => update.mutateAsync({ id, patch: { name } })} />
 * ```
 * Story: `components/domain/account-row.stories.tsx`.
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";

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
import { useFormProblems } from "@/hooks/use-form-problems";

import { FormErrorSummary } from "./form-error-summary";
import { SubmitButton } from "./submit-button";
import { TextField } from "./text-field";

const schema = z.object({ name: z.string().trim().min(1, "Enter a name for this account") });
type Values = z.infer<typeof schema>;
const FIELDS = ["name"] as const;

interface RenameFormProps {
  currentName: string;
  onRename: (name: string) => Promise<unknown>;
  onDone: () => void;
}

function RenameForm({ currentName, onRename, onDone }: RenameFormProps) {
  const form = useForm<Values>({
    resolver: zodResolver(schema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { name: currentName },
  });
  const problems = useFormProblems(form, FIELDS);
  const [pending, setPending] = useState(false);

  const submit = form.handleSubmit(async ({ name }) => {
    problems.reset();
    setPending(true);
    try {
      await onRename(name);
      onDone();
    } catch (error) {
      problems.apply(error);
    } finally {
      setPending(false);
    }
  });

  return (
    <form
      onSubmit={(event) => {
        void submit(event);
      }}
      noValidate
      className="grid gap-4"
      data-testid="rename-account-form"
    >
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <TextField
        label="Account name"
        autoComplete="off"
        {...form.register("name")}
        error={form.formState.errors.name?.message}
      />
      <DialogFooter>
        <DialogClose asChild>
          <Button variant="outline" type="button">
            Cancel
          </Button>
        </DialogClose>
        <SubmitButton pending={pending} pendingLabel="Saving…">
          Save name
        </SubmitButton>
      </DialogFooter>
    </form>
  );
}

interface RenameAccountDialogProps {
  accountName: string;
  /** Resolves when saved; rejects with the API error so the form can show it. */
  onRename: (name: string) => Promise<unknown>;
  "data-testid"?: string;
}

export function RenameAccountDialog({
  accountName,
  onRename,
  "data-testid": testId = "rename-account",
}: RenameAccountDialogProps) {
  const [open, setOpen] = useState(false);
  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button variant="outline" size="sm" data-testid={`${testId}-open`}>
          Rename<span className="sr-only"> {accountName}</span>
        </Button>
      </DialogTrigger>
      <DialogContent data-testid={`${testId}-dialog`}>
        <DialogHeader>
          <DialogTitle>Rename {accountName}</DialogTitle>
          <DialogDescription>
            This only changes the name you see in Headroom, not at your bank.
          </DialogDescription>
        </DialogHeader>
        <RenameForm
          currentName={accountName}
          onRename={onRename}
          onDone={() => {
            setOpen(false);
          }}
        />
      </DialogContent>
    </Dialog>
  );
}
