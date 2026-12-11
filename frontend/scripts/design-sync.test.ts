import { copyFileSync, mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";

import { afterEach, describe, expect, it } from "vitest";

import { buildDocs, extractSection, GENERATED_HEADER, syncDesignDocs } from "./design-sync.mjs";

const root = resolve(import.meta.dirname, "..");
const codexRoot = resolve(root, "../CODEX");
let scratch: string | undefined;

afterEach(() => {
  if (scratch !== undefined) rmSync(scratch, { recursive: true, force: true });
  scratch = undefined;
});

describe("design:sync (BLU-006 §13.1 caution 5)", () => {
  it("is idempotent: a second run writes nothing", () => {
    scratch = mkdtempSync(join(tmpdir(), "headroom-design-"));
    expect(syncDesignDocs(scratch, { codexRoot })).toEqual(["PRODUCT.md", "DESIGN.md"]);
    const first = readFileSync(join(scratch, "DESIGN.md"), "utf8");
    expect(syncDesignDocs(scratch, { codexRoot })).toEqual([]);
    expect(readFileSync(join(scratch, "DESIGN.md"), "utf8")).toBe(first);
  });

  it("the committed PRODUCT.md and DESIGN.md are up to date", () => {
    expect(syncDesignDocs(root, { codexRoot, check: true })).toEqual([]);
  });

  it("check mode reports a hand-edited file without writing", () => {
    scratch = mkdtempSync(join(tmpdir(), "headroom-design-"));
    copyFileSync(join(root, "PRODUCT.md"), join(scratch, "PRODUCT.md"));
    copyFileSync(join(root, "package.json"), join(scratch, "DESIGN.md"));
    expect(syncDesignDocs(scratch, { codexRoot, check: true })).toEqual(["DESIGN.md"]);
  });

  it("both files start with the GENERATED header and carry the CODEX sections", () => {
    const { product, design } = buildDocs(codexRoot);
    expect(product.startsWith(GENERATED_HEADER)).toBe(true);
    expect(design.startsWith(GENERATED_HEADER)).toBe(true);
    expect(product).toContain("## 5. Content & Voice");
    expect(design).toContain("### 7.2 Chart Palette");
    expect(design).toContain("## 3. Layout, Spacing & Breakpoints");
  });

  it("extractSection stops at the next level-2 heading", () => {
    const md = "## 1. A\nbody\n\n---\n\n## 2. B\nmore";
    expect(extractSection(md, 1)).toBe("## 1. A\nbody");
    expect(() => extractSection(md, 9)).toThrow(/§9/);
  });
});
