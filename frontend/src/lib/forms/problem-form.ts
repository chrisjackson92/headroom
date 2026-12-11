/**
 * Maps API failures onto a React Hook Form form (BLU-004 §5.2, BLU-006 §7 rule 4, GOV-004).
 *
 * Reading guide:
 * - `applyProblemToForm()` — 422 field errors → `form.setError`; everything else → messages.
 * - `collectErrorItems()`  — form errors + general messages → the error summary's list.
 * - `fieldId()`            — the DOM id every field and error-summary link agree on.
 *
 * Design decisions:
 * - Server `errors` keys are camelCase property paths (CON-001 §3.1). A key that is not one of
 *   the form's fields is NOT dropped: it joins the general messages, so no failure is silent.
 * - Only the first message per field is shown inline (GOV.UK: one error per field at a time).
 * - The server is authoritative; client schemas exist for fast feedback only.
 *
 * @example
 * ```ts
 * try { await save.mutateAsync(values); }
 * catch (error) { setGeneral(applyProblemToForm(error, form, ["email", "password"])); }
 * ```
 */
import type { FieldErrors, FieldValues, Path, UseFormReturn } from "react-hook-form";

import { actionErrorMessage } from "@/lib/api/error-messages";
import { ApiError } from "@/lib/api/problem";

/** Error-summary entry. `field` is set when the message can link to an input. */
export interface ErrorItem {
  field?: string;
  message: string;
}

const HTTP_UNPROCESSABLE = 422;

/** The DOM id of a field's input (also the target of its error-summary link). */
export function fieldId(name: string): string {
  return `field-${name}`;
}

/**
 * Applies a failed submit to the form. Returns the messages that could not be placed on a field
 * (the caller shows them in the error summary).
 */
export function applyProblemToForm<T extends FieldValues>(
  error: unknown,
  form: Pick<UseFormReturn<T>, "setError">,
  fields: readonly Path<T>[],
): string[] {
  if (!(error instanceof ApiError) || error.status !== HTTP_UNPROCESSABLE) {
    return [actionErrorMessage(error)];
  }
  const general: string[] = [];
  for (const [path, messages] of Object.entries(error.fieldErrors)) {
    const field = fields.find((name) => name === path);
    const first = messages[0];
    if (first === undefined) continue;
    if (field === undefined) general.push(first);
    else form.setError(field, { type: "server", message: first });
  }
  return general.length > 0 || Object.keys(error.fieldErrors).length > 0
    ? general
    : [actionErrorMessage(error)];
}

function messageOf(error: unknown): string | undefined {
  if (typeof error !== "object" || error === null || !("message" in error)) return undefined;
  const { message } = error;
  return typeof message === "string" && message.length > 0 ? message : undefined;
}

/** Flattens form errors (in field order) plus general messages into summary entries. */
export function collectErrorItems<T extends FieldValues>(
  errors: FieldErrors<T>,
  general: readonly string[] = [],
): ErrorItem[] {
  const items: ErrorItem[] = [];
  for (const [field, error] of Object.entries(errors)) {
    const message = messageOf(error);
    if (message !== undefined) items.push({ field, message });
  }
  return [...items, ...general.map((message) => ({ message }))];
}
