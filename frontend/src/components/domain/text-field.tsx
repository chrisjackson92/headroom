/**
 * A labelled text input with hint and inline error, following the GOV.UK pattern (BLU-006 §7).
 *
 * **Design decisions:**
 * - The label sits above the field and is always visible; hint text sits under the label;
 *   the inline error sits above the input (GOV.UK order), prefixed with a visually hidden
 *   "Error:" and an icon, so it never relies on colour alone.
 * - The input's id is `fieldId(name)`, the same id the error summary links to.
 * - `aria-describedby` lists the hint and the error; `aria-invalid` is set only with an error.
 * - Required fields are not asterisked; optional ones say "(optional)" (BLU-006 §7 rule 5).
 * - Works with React Hook Form: spread `{...form.register("email")}` (React 19 passes `ref` as a
 *   prop). Error text uses `--destructive`, which is 4.5:1 on both surfaces (EVO-003).
 *
 * Used by: auth forms, settings forms. Related: `FormErrorSummary`, `PasswordField`.
 *
 * @example
 * ```tsx
 * <TextField label="Email address" type="email" autoComplete="username"
 *   {...form.register("email")} error={form.formState.errors.email?.message} />
 * ```
 * Story: `components/domain/text-field.stories.tsx`.
 */
import { OctagonX } from "lucide-react";
import type { ComponentProps, ReactNode } from "react";

import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { fieldId } from "@/lib/forms/problem-form";

export interface TextFieldProps extends Omit<ComponentProps<"input">, "id" | "name"> {
  /** Form field name; also the basis of the input id and test id. */
  name: string;
  label: string;
  hint?: ReactNode;
  error?: string | undefined;
  /** Adds "(optional)" to the label. */
  optional?: boolean;
  /** Content shown beside the input (for example the show/hide password button). */
  adornment?: ReactNode;
}

export function TextField({
  name,
  label,
  hint,
  error,
  optional = false,
  adornment,
  className,
  ...inputProps
}: TextFieldProps) {
  const id = fieldId(name);
  const hintId = `${id}-hint`;
  const errorId = `${id}-error`;
  const hasError = error !== undefined && error.length > 0;
  const describedBy = [hint === undefined ? null : hintId, hasError ? errorId : null]
    .filter((value): value is string => value !== null)
    .join(" ");

  return (
    <div className="grid gap-2" data-testid={`${name}-field`}>
      <Label htmlFor={id} className="text-body leading-snug">
        {label}
        {optional && <span className="font-normal text-text-secondary"> (optional)</span>}
      </Label>
      {hint !== undefined && (
        <p id={hintId} className="text-small text-text-secondary">
          {hint}
        </p>
      )}
      {hasError && (
        <p
          id={errorId}
          className="flex items-start gap-2 text-small font-medium text-destructive"
          data-testid={`${name}-error`}
        >
          <OctagonX aria-hidden="true" className="mt-0.5 size-4 shrink-0" />
          <span>
            <span className="sr-only">Error:</span> {error}
          </span>
        </p>
      )}
      <div className="flex items-start gap-2">
        <Input
          id={id}
          name={name}
          aria-invalid={hasError ? true : undefined}
          aria-describedby={describedBy.length > 0 ? describedBy : undefined}
          className={className}
          data-testid={name}
          {...inputProps}
        />
        {adornment}
      </div>
    </div>
  );
}
