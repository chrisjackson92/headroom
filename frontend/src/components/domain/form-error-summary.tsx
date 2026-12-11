/**
 * The GOV.UK error summary: lists every problem with a form and takes focus when a submit fails
 * (BLU-006 §7 rule 3, GOV-004).
 *
 * **Design decisions:**
 * - `role="alert"` announces it; focus moves to it on every failed attempt (`attempt` changes
 *   or the number of items changes), so keyboard and screen-reader users land on the problems.
 * - Each field error links to its input and moves focus there on click (a plain anchor would
 *   work too, but would add a hash to the URL that the router does not own).
 * - General messages (not tied to a field) are listed as plain text.
 * - Colour is never the only signal: a bold heading, a border and an icon accompany it.
 *
 * Used by: every form. Related: `useFormProblems`, `TextField`, `PageHeader` (`hasError`).
 *
 * @example
 * ```tsx
 * <FormErrorSummary items={problems.items} attempt={problems.attempt} />
 * ```
 * Story: `components/domain/form-error-summary.stories.tsx`.
 */
import { OctagonX } from "lucide-react";
import { useEffect, useRef } from "react";

import { type ErrorItem, fieldId } from "@/lib/forms/problem-form";

interface FormErrorSummaryProps {
  items: readonly ErrorItem[];
  /** Submit counter; every new attempt re-focuses the summary while errors remain. */
  attempt?: number;
}

export function FormErrorSummary({ items, attempt = 0 }: FormErrorSummaryProps) {
  const ref = useRef<HTMLDivElement>(null);
  const count = items.length;

  useEffect(() => {
    if (count > 0) ref.current?.focus();
  }, [count, attempt]);

  if (count === 0) return null;
  return (
    <div
      ref={ref}
      role="alert"
      tabIndex={-1}
      className="mb-6 rounded-md border-2 border-destructive p-4"
      data-testid="error-summary"
    >
      <h2 className="flex items-center gap-2 text-heading-md text-destructive">
        <OctagonX aria-hidden="true" className="size-5 shrink-0" />
        There is a problem
      </h2>
      <ul className="mt-2 list-disc pl-6">
        {items.map(({ field, message }) => (
          <li key={`${field ?? "general"}:${message}`}>
            {field === undefined ? (
              <span data-testid="error-summary-general">{message}</span>
            ) : (
              <a
                href={`#${fieldId(field)}`}
                className="font-medium text-destructive underline"
                onClick={(event) => {
                  event.preventDefault();
                  document.getElementById(fieldId(field))?.focus();
                }}
                data-testid={`error-summary-link-${field}`}
              >
                {message}
              </a>
            )}
          </li>
        ))}
      </ul>
    </div>
  );
}
