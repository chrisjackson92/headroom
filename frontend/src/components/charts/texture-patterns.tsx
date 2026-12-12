/**
 * Pattern fills so a series is never identified by colour alone (BLU-004 §7.4 table-and-keyboard
 * rules, dataviz "texture"): the same series colour with directional hairlines, 45° and 135°
 * alternating by series position.
 *
 * **Design decisions:**
 * - Pattern ids derive from the chart instance id plus the series key, so two charts on one page
 *   never share (or clobber) a pattern.
 * - Lines are drawn in the surface colour, so the texture follows the light and dark theme.
 *
 * Used by: bar and area charts, behind `ChartFrame`'s "Use patterns" switch.
 *
 * @example
 * ```tsx
 * <BarChart><TexturePatterns prefix={prefix} series={series} />{...}</BarChart>
 * ```
 */
import { type ChartSeries, seriesColor } from "./series";

const PATTERN_SIZE = 7;
const LINE_WIDTH = 2;
const ANGLES = [45, 135] as const;

/** Makes a chart-instance id safe inside `url(#…)`. */
export function patternPrefix(rawId: string): string {
  return `tx-${rawId.replace(/[^a-zA-Z0-9_-]/g, "")}`;
}

/** The `fill` for a series: its pattern when textured, else its colour. */
export function seriesFill(
  prefix: string,
  series: readonly ChartSeries[],
  key: string,
  textured: boolean,
): string {
  return textured ? `url(#${prefix}-${key})` : seriesColor(series, key);
}

interface TexturePatternsProps {
  prefix: string;
  series: readonly ChartSeries[];
}

export function TexturePatterns({ prefix, series }: TexturePatternsProps) {
  return (
    <defs>
      {series.map((s, index) => (
        <pattern
          key={s.key}
          id={`${prefix}-${s.key}`}
          width={PATTERN_SIZE}
          height={PATTERN_SIZE}
          patternUnits="userSpaceOnUse"
          patternTransform={`rotate(${String(ANGLES[index % ANGLES.length] ?? 45)})`}
        >
          <rect width={PATTERN_SIZE} height={PATTERN_SIZE} fill={seriesColor(series, s.key)} />
          <line
            x1="0"
            y1="0"
            x2="0"
            y2={PATTERN_SIZE}
            stroke="var(--surface)"
            strokeWidth={LINE_WIDTH}
          />
        </pattern>
      ))}
    </defs>
  );
}
