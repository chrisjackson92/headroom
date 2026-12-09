import { resolve } from "node:path";

import { describe, expect, it } from "vitest";

import { checkHexColors, findHexLiterals } from "./check-hex-colors.mjs";

describe("check-hex-colors (BLU-004 §7: tokens only)", () => {
  it("finds 3, 4, 6 and 8 digit hex literals", () => {
    const text = 'a { color: #fff; }\nconst c = "#1b64be";\nx = "#1b64be80"; y = "#abcd"';
    expect(findHexLiterals(text).map((h) => h.match)).toEqual([
      "#fff",
      "#1b64be",
      "#1b64be80",
      "#abcd",
    ]);
  });

  it("ignores anchors, ids and longer words", () => {
    expect(findHexLiterals('href="#main-content" #section #facade1x')).toEqual([]);
  });

  it("the shipped src/ tree is clean", () => {
    const root = resolve(import.meta.dirname, "..");
    expect(checkHexColors(root)).toEqual([]);
  });
});
