/**
 * Collects a form's client errors, server field errors and general failures into one list for
 * the GOV.UK error summary (BLU-006 §7).
 *
 * - `items`   — everything to list in the summary (field errors link to their input).
 * - `apply()` — call from `catch` after a failed submit: 422 → fields, anything else → general.
 * - `reset()` — call at the start of each submit so stale general messages disappear.
 * - `attempt` — the submit counter; the summary re-focuses on every failed attempt.
 *
 * @example
 * ```tsx
 * const problems = useFormProblems(form, ["email", "password"]);
 * <FormErrorSummary items={problems.items} attempt={problems.attempt} />
 * ```
 */
import { useCallback, useState } from "react";
import type { FieldValues, Path, UseFormReturn } from "react-hook-form";

import { applyProblemToForm, collectErrorItems, type ErrorItem } from "@/lib/forms/problem-form";

export interface FormProblems {
  items: ErrorItem[];
  attempt: number;
  hasErrors: boolean;
  apply: (error: unknown) => void;
  /** Shows a message that is not tied to a field. */
  report: (message: string) => void;
  reset: () => void;
}

export function useFormProblems<T extends FieldValues>(
  form: UseFormReturn<T>,
  fields: readonly Path<T>[],
): FormProblems {
  const [general, setGeneral] = useState<readonly string[]>([]);
  const { setError } = form;
  const { errors, submitCount } = form.formState;

  const apply = useCallback(
    (error: unknown) => {
      setGeneral(applyProblemToForm<T>(error, { setError }, fields));
    },
    [setError, fields],
  );
  const report = useCallback((message: string) => {
    setGeneral([message]);
  }, []);
  const reset = useCallback(() => {
    setGeneral([]);
  }, []);

  const items = collectErrorItems(errors, general);
  return { items, attempt: submitCount, hasErrors: items.length > 0, apply, report, reset };
}
