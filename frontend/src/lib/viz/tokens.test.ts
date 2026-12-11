import { describe, expect, it } from "vitest";

import { contrastRatio, readThemes, type TokenMap } from "@/test/css-tokens";

import { CATEGORICAL, CHROME, DEEMPHASIS, SEQUENTIAL, STATUS } from "./tokens";

/** WCAG 2.2 AA: normal text 4.5:1 (1.4.3); UI components and graphics 3:1 (1.4.11). */
const AA_TEXT = 4.5;
const AA_NON_TEXT = 3;

const { light, dark, darkMedia } = readThemes();

function token(map: TokenMap, name: string): string {
  const value = map[name];
  if (value === undefined) throw new Error(`Missing token ${name}`);
  return value;
}

/** `--primary-foreground` is a reference to another token; resolve one level. */
function resolve(map: TokenMap, name: string, fallback: TokenMap): string {
  const value = map[name] ?? fallback[name] ?? "";
  const ref = /^var\((--[\w-]+)\)$/.exec(value);
  return ref?.[1] === undefined ? value : (map[ref[1]] ?? token(fallback, ref[1]));
}

describe.each([
  ["light", light, light],
  ["dark", dark, light],
])("%s theme text contrast (BLU-004 §7.1, WCAG 1.4.3)", (_name, theme, base) => {
  const surfaces = [token(theme, "--page"), token(theme, "--surface")];

  it.each(["--text-primary", "--text-secondary", "--primary"])(
    "%s is at least 4.5:1 on page and surface",
    (name) => {
      for (const surface of surfaces) {
        expect(contrastRatio(token(theme, name), surface)).toBeGreaterThanOrEqual(AA_TEXT);
      }
    },
  );

  it("button label on --primary is at least 4.5:1", () => {
    const label = resolve(theme, "--primary-foreground", base);
    expect(contrastRatio(label, token(theme, "--primary"))).toBeGreaterThanOrEqual(AA_TEXT);
  });

  it("--destructive is at least 4.5:1 as text on page and surface (EVO-003 item 1)", () => {
    for (const surface of surfaces) {
      expect(contrastRatio(token(theme, "--destructive"), surface)).toBeGreaterThanOrEqual(AA_TEXT);
    }
  });

  it("destructive button label (--destructive-foreground on --destructive) is at least 4.5:1", () => {
    const label = token(theme, "--destructive-foreground");
    expect(contrastRatio(label, token(theme, "--destructive"))).toBeGreaterThanOrEqual(AA_TEXT);
  });
});

describe("--status-critical stays the BLU-004 §7.2 indicator colour (non-text, 3:1)", () => {
  it.each([
    ["light", light],
    ["dark", dark],
  ] as const)("%s: unchanged and at least 3:1 on page and surface", (_name, theme) => {
    expect(token(light, "--status-critical")).toBe(STATUS.critical);
    for (const surface of [token(theme, "--page"), token(theme, "--surface")]) {
      expect(contrastRatio(STATUS.critical, surface)).toBeGreaterThanOrEqual(AA_NON_TEXT);
    }
  });
});

describe("dark tokens are declared identically for the override and the OS preference", () => {
  it("matches", () => {
    expect(darkMedia).toEqual(dark);
  });
});

describe("lib/viz/tokens.ts mirrors globals.css (BLU-004 §7.2)", () => {
  it.each([
    ["light", light, CATEGORICAL.light, DEEMPHASIS.light, CHROME.light],
    ["dark", dark, CATEGORICAL.dark, DEEMPHASIS.dark, CHROME.dark],
  ] as const)("%s categorical slots, de-emphasis and chrome", (_n, css, slots, grey, chrome) => {
    slots.forEach((hex, index) => {
      expect(token(css, `--chart-${String(index + 1)}`)).toBe(hex);
    });
    expect(token(css, "--chart-deemphasis")).toBe(grey);
    expect(token(css, "--grid")).toBe(chrome.grid);
    expect(token(css, "--axis")).toBe(chrome.axis);
  });

  it("sequential ramp and status colours", () => {
    expect(token(light, "--chart-sequential-start")).toBe(SEQUENTIAL.start);
    expect(token(light, "--chart-sequential-end")).toBe(SEQUENTIAL.end);
    expect(token(light, "--status-good")).toBe(STATUS.good);
    expect(token(light, "--status-warning")).toBe(STATUS.warning);
    expect(token(light, "--status-serious")).toBe(STATUS.serious);
    expect(token(light, "--status-critical")).toBe(STATUS.critical);
  });
});
