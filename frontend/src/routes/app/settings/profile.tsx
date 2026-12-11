/**
 * Settings › Profile: display name and time zone (CON-002 §2 `PATCH /api/me`, T-031).
 *
 * **Design decisions:**
 * - Saving is acknowledged at once with a toast (BLU-006 §6, under 400 ms): the cache is updated
 *   optimistically (a name and a zone are not money figures, BLU-004 §3.3) and rolls back, with
 *   the toast dismissed and the error summary shown, if the server refuses.
 * - The time zone is a searchable list from `Intl.supportedValuesOf`; the server's 422 is
 *   authoritative and maps onto the same field.
 *
 * Route: `PAGES.settingsProfile` (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { toast } from "sonner";
import { z } from "zod";

import { FormErrorSummary } from "@/components/domain/form-error-summary";
import { SubmitButton } from "@/components/domain/submit-button";
import { TextField } from "@/components/domain/text-field";
import { TimeZoneField } from "@/components/domain/time-zone-field";
import { PageHeader } from "@/components/layout/page-header";
import { useUpdateProfile } from "@/hooks/api/use-me";
import { useCurrentUser } from "@/hooks/use-auth";
import { useFormProblems } from "@/hooks/use-form-problems";
import { DISPLAY_NAME_MAX, timeZoneSchema } from "@/lib/auth/schemas";

import { PAGES } from "../../route-manifest";

const schema = z.object({
  displayName: z
    .string()
    .trim()
    .min(1, "Enter your name")
    .max(DISPLAY_NAME_MAX, `Name must be ${String(DISPLAY_NAME_MAX)} characters or fewer`),
  timeZone: timeZoneSchema,
});
type ProfileValues = z.infer<typeof schema>;
const FIELDS = ["displayName", "timeZone"] as const;

export function Component() {
  const me = useCurrentUser();
  const update = useUpdateProfile();
  const form = useForm<ProfileValues>({
    resolver: zodResolver(schema),
    mode: "onSubmit",
    reValidateMode: "onBlur",
    defaultValues: { displayName: me.displayName, timeZone: me.timeZone },
  });
  const problems = useFormProblems(form, FIELDS);
  const { errors } = form.formState;

  const submit = form.handleSubmit(async (values) => {
    problems.reset();
    const toastId = toast.success("Profile saved");
    try {
      await update.mutateAsync(values);
    } catch (error) {
      toast.dismiss(toastId);
      problems.apply(error);
    }
  });

  return (
    <article className="max-w-[720px]">
      <PageHeader
        title={PAGES.settingsProfile.title}
        description="How Headroom addresses you, and the time zone it uses for dates."
        hasError={problems.hasErrors}
      />
      <FormErrorSummary items={problems.items} attempt={problems.attempt} />
      <form
        onSubmit={(event) => {
          void submit(event);
        }}
        noValidate
        className="grid gap-6"
        data-testid="profile-form"
      >
        <TextField
          label="Display name"
          autoComplete="name"
          {...form.register("displayName")}
          error={errors.displayName?.message}
        />
        <div className="grid gap-2">
          <p className="text-small text-text-secondary">
            Signed in as <span className="font-medium text-text-primary">{me.email}</span>
          </p>
        </div>
        <TimeZoneField {...form.register("timeZone")} error={errors.timeZone?.message} />
        <div className="flex justify-end max-md:justify-stretch">
          <SubmitButton pending={update.isPending} pendingLabel="Saving…">
            Save profile
          </SubmitButton>
        </div>
      </form>
    </article>
  );
}
