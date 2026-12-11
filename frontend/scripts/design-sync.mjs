#!/usr/bin/env node
/**
 * Generates `PRODUCT.md` and `DESIGN.md` (the context files Impeccable reads) from CODEX, so the
 * CODEX stays the single source of truth (BLU-006 §13.1 caution 5). Never edit the outputs.
 *
 * - PRODUCT.md ← BLU-006 §1, §4–§11 (precedence, numbers, voice, states, forms, navigation,
 *   motion, tables, accessibility).
 * - DESIGN.md  ← BLU-004 §7 (tokens, chart palette and forms, marks, typography) + BLU-006 §3
 *   (layout, spacing, breakpoints).
 *
 * Deterministic: no timestamps; sections are copied verbatim with LF line endings, so a second
 * run produces no diff. `--check` exits 1 when the committed files are stale (CI).
 */
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { fileURLToPath } from "node:url";

export const GENERATED_HEADER =
  "<!-- GENERATED FROM CODEX — DO NOT EDIT. Run `npm run design:sync`. -->";
const BLU_004 = "20_BLUEPRINTS/BLU-004_Frontend_Architecture.md";
const BLU_006 = "20_BLUEPRINTS/BLU-006_UI_UX_Standards.md";
const PRODUCT_SECTIONS = [1, 4, 5, 6, 7, 8, 9, 10, 11];
const DESIGN_SECTIONS_006 = [3];
const DESIGN_SECTIONS_004 = [7];

/**
 * @param {string} path
 * @returns {string}
 */
function readLf(path) {
  return readFileSync(path, "utf8").replace(/\r\n/g, "\n");
}

/**
 * @param {string} markdown
 * @returns {string}
 */
function version(markdown) {
  return /^version:\s*(\S+)/m.exec(markdown)?.[1] ?? "unknown";
}

/**
 * Returns `## N. Title` through the line before the next `## ` heading, without trailing rules.
 * @param {string} markdown
 * @param {number} number
 * @returns {string}
 */
export function extractSection(markdown, number) {
  const lines = markdown.split("\n");
  const start = lines.findIndex((line) => line.startsWith(`## ${String(number)}. `));
  if (start === -1) throw new Error(`Section §${String(number)} not found`);
  let end = lines.findIndex((line, i) => i > start && line.startsWith("## "));
  if (end === -1) end = lines.length;
  return lines
    .slice(start, end)
    .join("\n")
    .replace(/(\n---\s*)+$/, "")
    .replace(/\s+$/, "");
}

/**
 * @param {string} codexRoot path to CODEX/
 * @returns {{ product: string; design: string }}
 */
export function buildDocs(codexRoot) {
  const blu004 = readLf(resolve(codexRoot, BLU_004));
  const blu006 = readLf(resolve(codexRoot, BLU_006));
  const sources = `Sources: BLU-006 v${version(blu006)}, BLU-004 v${version(blu004)}.`;
  const join = (/** @type {string[]} */ parts) => `${parts.join("\n\n")}\n`;

  const product = join([
    GENERATED_HEADER,
    "# Headroom — Product and UX Context",
    `> ${sources} CODEX wins over this file and over Impeccable (BLU-006 §1).`,
    ...PRODUCT_SECTIONS.map((n) => extractSection(blu006, n)),
  ]);
  const design = join([
    GENERATED_HEADER,
    "# Headroom — Design System",
    `> ${sources} Tokens live in \`src/styles/globals.css\` and \`src/lib/viz/tokens.ts\`.`,
    ...DESIGN_SECTIONS_006.map((n) => extractSection(blu006, n)),
    ...DESIGN_SECTIONS_004.map((n) => extractSection(blu004, n)),
  ]);
  return { product, design };
}

/**
 * Writes (or, with `check`, compares) the generated files. Returns the names that differed.
 * @param {string} frontendRoot
 * @param {{ check?: boolean; codexRoot?: string }} [options]
 * @returns {string[]}
 */
export function syncDesignDocs(frontendRoot, options = {}) {
  const codexRoot = options.codexRoot ?? resolve(frontendRoot, "../CODEX");
  const { product, design } = buildDocs(codexRoot);
  /** @type {string[]} */
  const changed = [];
  for (const [name, content] of /** @type {const} */ ([
    ["PRODUCT.md", product],
    ["DESIGN.md", design],
  ])) {
    const path = resolve(frontendRoot, name);
    const current = existsSync(path) ? readLf(path) : "";
    if (current === content) continue;
    changed.push(name);
    if (options.check !== true) writeFileSync(path, content);
  }
  return changed;
}

const isMain = process.argv[1] !== undefined && fileURLToPath(import.meta.url) === process.argv[1];
if (isMain) {
  const root = fileURLToPath(new URL("..", import.meta.url));
  const check = process.argv.includes("--check");
  const changed = syncDesignDocs(root, { check });
  if (check && changed.length > 0) {
    console.error(`Stale: ${changed.join(", ")}. Run \`npm run design:sync\`.`);
    process.exit(1);
  }
  console.log(
    `design:sync: ${changed.length === 0 ? "up to date" : `wrote ${changed.join(", ")}`}`,
  );
}
