/**
 * Test helpers that read the design tokens straight from `styles/globals.css`, so tests check
 * the shipped values rather than a copy, plus the WCAG 2.x contrast formula.
 */
import globalsCss from "@/styles/globals.css?raw";

export type TokenMap = Record<string, string>;

const LINEAR_THRESHOLD = 0.04045;
const HEX_PAIR = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i;

/** Returns the declarations of the first rule block whose selector text matches exactly. */
export function readTokenBlock(selector: string, css: string = globalsCss): TokenMap {
  const start = css.indexOf(`${selector} {`);
  if (start === -1) throw new Error(`Selector not found in globals.css: ${selector}`);
  const end = css.indexOf("}", start);
  const body = css.slice(start + selector.length + 2, end);
  const tokens: TokenMap = {};
  for (const match of body.matchAll(/(--[\w-]+):\s*([^;]+);/g)) {
    const [, name, value] = match;
    if (name !== undefined && value !== undefined) tokens[name] = value.trim();
  }
  return tokens;
}

/** Light tokens (`:root`) and the two dark declarations (override and OS media query). */
export function readThemes(): { light: TokenMap; dark: TokenMap; darkMedia: TokenMap } {
  return {
    light: readTokenBlock(":root"),
    dark: readTokenBlock(':root[data-theme="dark"]'),
    darkMedia: readTokenBlock(':root:not([data-theme="light"])'),
  };
}

function channel(value: number): number {
  const srgb = value / 255;
  return srgb <= LINEAR_THRESHOLD ? srgb / 12.92 : ((srgb + 0.055) / 1.055) ** 2.4;
}

/** WCAG relative luminance of a `#rrggbb` colour. */
export function luminance(hex: string): number {
  const match = HEX_PAIR.exec(hex);
  if (match === null) throw new Error(`Not a #rrggbb colour: ${hex}`);
  const [r, g, b] = match.slice(1).map((part) => channel(Number.parseInt(part, 16)));
  return 0.2126 * (r ?? 0) + 0.7152 * (g ?? 0) + 0.0722 * (b ?? 0);
}

/** WCAG contrast ratio between two `#rrggbb` colours (1–21). */
export function contrastRatio(foreground: string, background: string): number {
  const a = luminance(foreground);
  const b = luminance(background);
  return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
}
