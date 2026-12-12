/**
 * One ratio against its own limit: name, a bar, and "$412 of $500" (BLU-004 §7.3).
 *
 * **Design decisions:**
 * - The numbers are from the API; the bar's fill is chart scaling (value over limit, capped at
 *   the track) and no percentage is shown or computed (CON-001 §8).
 * - Colour never carries state alone: `warning` and `over` add an icon AND a word
 *   (BLU-004 §7.2, "Near the limit" / "Over"). The status is decided by the server/caller.
 * - Track and fill are tints of categorical slot 1 (the single blue hue). The sequential ramp
 *   end colour fails 3:1 on the dark surface, so the selected slot-1 value is used in both
 *   themes (recorded as a note in SPR-003-FE).
 * - `role="meter"` with `aria-valuetext` gives screen readers "$412.00 of $500.00".
 *
 * Used by: `MeterList` (budget lines, spending limits, goals).
 *
 * @example
 * ```tsx
 * <Meter label="Dining" value={412} max={500} />
 * <Meter label="Groceries" value={560} max={500} status="over" />
 * ```
 * Story: `components/charts/meter.stories.tsx`.
 */
import { AlertTriangle, OctagonX } from "lucide-react";
import { useId } from "react";

import { formatMoney, spokenMoney } from "@/lib/money";

export type MeterStatus = "ok" | "warning" | "over";

const STATUS_VISUAL = {
  ok: null,
  warning: { Icon: AlertTriangle, word: "Near the limit", tone: "text-status-warning" },
  over: { Icon: OctagonX, word: "Over", tone: "text-status-critical" },
} as const;

export interface MeterProps {
  label: string;
  /** Amount used, from the API. */
  value: number;
  /** The limit, from the API. */
  max: number;
  /** Decided by the server; defaults to `ok`. */
  status?: MeterStatus;
  "data-testid"?: string;
}

/** Fill width in percent of the track; chart scaling only, capped to the track. */
function fillPercent(value: number, max: number): number {
  if (!Number.isFinite(value) || !Number.isFinite(max) || max <= 0 || value <= 0) return 0;
  return Math.min(100, (value / max) * 100);
}

export function Meter({
  label,
  value,
  max,
  status = "ok",
  "data-testid": testId = "meter",
}: MeterProps) {
  const labelId = useId();
  const visual = STATUS_VISUAL[status];
  const valueText = `${spokenMoney(value, { sign: "never" })} of ${spokenMoney(max, { sign: "never" })}`;
  return (
    <div className="grid gap-1" data-testid={testId}>
      <div className="flex items-baseline justify-between gap-3">
        <span id={labelId} className="min-w-0 truncate text-text-primary">
          {label}
        </span>
        <span className="shrink-0 text-small tabular-nums text-text-secondary">
          {formatMoney(value, { sign: "never" })} of {formatMoney(max, { sign: "never" })}
        </span>
      </div>
      <div
        role="meter"
        aria-labelledby={labelId}
        aria-valuemin={0}
        aria-valuemax={max}
        aria-valuenow={Math.min(value, max)}
        aria-valuetext={valueText}
        className="h-2 overflow-hidden rounded-full bg-[color-mix(in_srgb,var(--chart-1)_20%,var(--surface))]"
      >
        <div
          className="h-full rounded-full bg-chart-1"
          style={{ width: `${String(fillPercent(value, max))}%` }}
          data-testid={`${testId}-fill`}
        />
      </div>
      {visual !== null && (
        <p
          className="flex items-center gap-1 text-small text-text-primary"
          data-testid={`${testId}-status`}
        >
          <visual.Icon aria-hidden="true" className={`size-4 ${visual.tone}`} />
          {visual.word}
        </p>
      )}
    </div>
  );
}
