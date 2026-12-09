/**
 * Displays one API money value with tabular figures and an accessible sign (BLU-006 §4).
 *
 * **Design decisions:**
 * - Display only: the value is formatted, never computed (CON-001 §8).
 * - Direction is never colour-only: the visible text carries `−`/`+`, and screen readers hear
 *   "minus"/"plus" through a visually hidden twin (U+2212 is announced inconsistently).
 * - `<data value>` keeps the raw number machine-readable.
 * - No colour for income/expense (BLU-004 §7.2): callers add words or icons for meaning.
 *
 * Used by: tables, stat tiles, transaction rows (later sprints). Related: `lib/money.ts`.
 *
 * @example
 * ```tsx
 * <MoneyText amount={-42.1} sign="always" />   // −$42.10, read as "minus $42.10"
 * <MoneyText amount={3481.22} sign="never" />  // $3,481.22
 * ```
 * Story: `components/domain/money-text.stories.tsx`.
 */
import { cn } from "@/lib/cn";
import { formatMoney, type MoneySign, spokenMoney } from "@/lib/money";

interface MoneyTextProps {
  /** Money from the API (CON-001 §8). */
  amount: number;
  /** Sign rule: `auto` (default), `always` (transaction lists), `never` (balances). */
  sign?: MoneySign;
  className?: string;
  "data-testid"?: string;
}

export function MoneyText({
  amount,
  sign = "auto",
  className,
  "data-testid": testId = "money-text",
}: MoneyTextProps) {
  const visible = formatMoney(amount, { sign });
  const spoken = spokenMoney(amount, { sign });
  return (
    <data
      value={Number.isFinite(amount) ? String(amount) : ""}
      className={cn("whitespace-nowrap tabular-nums", className)}
      data-testid={testId}
    >
      <span aria-hidden="true">{visible}</span>
      <span className="sr-only">{spoken}</span>
    </data>
  );
}
