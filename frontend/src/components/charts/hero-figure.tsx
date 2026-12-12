/**
 * The one headline figure of a page, at least 48 px (BLU-004 §7.3, "Hero figure").
 *
 * **Design decisions:**
 * - At most one per page (BLU-006 §14 #8). The figure is a formatted API value; this component
 *   never derives it.
 * - `detail` holds the secondary line ("$59/day · on track") and `meter` the supporting bar, so
 *   the figure never stands alone without context.
 * - Negative states keep the sign and add words in `detail`; colour is not the only cue.
 *
 * Used by: Dashboard Safe-to-Spend (SPR-005).
 *
 * @example
 * ```tsx
 * <HeroFigure label="Safe to spend" amount={1840} detail="$59/day left for flexible spending" />
 * ```
 * Story: `components/charts/hero-figure.stories.tsx`.
 */
import type { ReactNode } from "react";

import { MoneyText } from "@/components/domain/money-text";

interface HeroFigureProps {
  label: string;
  amount: number;
  detail?: ReactNode;
  meter?: ReactNode;
  "data-testid"?: string;
}

export function HeroFigure({
  label,
  amount,
  detail,
  meter,
  "data-testid": testId = "hero-figure",
}: HeroFigureProps) {
  return (
    <article className="grid gap-2" aria-label={label} data-testid={testId}>
      <p className="text-small text-text-secondary">{label}</p>
      <p className="text-hero text-text-primary">
        <MoneyText amount={amount} data-testid={`${testId}-value`} />
      </p>
      {detail !== undefined && (
        <p className="text-text-secondary" data-testid={`${testId}-detail`}>
          {detail}
        </p>
      )}
      {meter}
    </article>
  );
}
