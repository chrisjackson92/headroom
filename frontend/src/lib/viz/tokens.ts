/**
 * Chart palette and mark constants for `components/charts` (BLU-004 §7.2, §7.4).
 *
 * Design decisions:
 * - Mirrors the CSS variables in `styles/globals.css`. Recharts needs concrete colours for
 *   SVG attributes and exported tables, so the values live here too; `tokens.test.ts` fails if
 *   the two drift apart.
 * - The palette is validated (dataviz validator, 2026-12-09). Do not alter it without re-running
 *   the validator and an EVO (BLU-004 §7.2).
 * - Status colours are reserved for state and are never a series colour.
 *
 * Related: BLU-004 §7, GOV-003 §8.5 (`as const`).
 *
 * @example
 * ```ts
 * import { CATEGORICAL } from "@/lib/viz/tokens";
 * const incomeColour = CATEGORICAL.light[0]; // slot 1
 * ```
 */

/** Categorical series colours, slots 1–8 in fixed order (index 0 = slot 1). */
export const CATEGORICAL = {
  light: ["#257de0", "#f47230", "#00b894", "#f2a600", "#ee7fac", "#008a17", "#6a4ce2", "#ec4647"],
  dark: ["#338ced", "#e76624", "#00a888", "#d28e05", "#e24d8b", "#0aac23", "#9887ef", "#eb6263"],
} as const;

/** De-emphasis grey for "Other" and the prior-year series (BLU-004 §7.2). */
export const DEEMPHASIS = { light: "#c2c2c2", dark: "#474747" } as const;

/** Single-hue sequential blue ramp, light → dark (BLU-004 §7.2). */
export const SEQUENTIAL = { start: "#cce3fd", end: "#0e3d7e" } as const;

/** Reserved status colours; always paired with an icon and a label. */
export const STATUS = {
  good: "#0aac23",
  warning: "#fbb315",
  serious: "#f18a59",
  critical: "#dc3c3d",
} as const;

/** Chart chrome (BLU-004 §7.1). */
export const CHROME = {
  light: { grid: "#e7e7e7", axis: "#c2c2c2" },
  dark: { grid: "#303030", axis: "#474747" },
} as const;

/** Mark specs (BLU-004 §7.4), in CSS pixels. */
export const MARKS = {
  barRadius: 4,
  barGap: 2,
  lineWidth: 2,
  markerSize: 8,
} as const;

/** Maximum categorical series per chart before folding into "Other" (BLU-004 §7.3). */
export const MAX_CATEGORICAL_SERIES = 7;
