/**
 * A list of aligned meters: budget lines, spending limits, goals (BLU-004 §7.3).
 *
 * **Design decisions:**
 * - A real `<ul>` so screen readers announce "list, N items".
 * - Rows share one layout, so the bars align down the page.
 * - Empty lists render nothing; the caller owns the empty state (BLU-006 §6).
 *
 * Used by: Budget, Goals (later sprints).
 *
 * @example
 * ```tsx
 * <MeterList label="Spending limits" items={[{ id: "1", label: "Dining", value: 412, max: 500 }]} />
 * ```
 * Story: `components/charts/meter.stories.tsx`.
 */
import { Meter, type MeterProps } from "./meter";

export interface MeterListItem extends Omit<MeterProps, "data-testid"> {
  id: string;
}

interface MeterListProps {
  /** Accessible name of the list. */
  label: string;
  items: readonly MeterListItem[];
  "data-testid"?: string;
}

export function MeterList({ label, items, "data-testid": testId = "meter-list" }: MeterListProps) {
  if (items.length === 0) return null;
  return (
    <ul aria-label={label} className="grid gap-4" data-testid={testId}>
      {items.map(({ id, ...meter }) => (
        <li key={id}>
          <Meter {...meter} data-testid={`${testId}-item-${id}`} />
        </li>
      ))}
    </ul>
  );
}
