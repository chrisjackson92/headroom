#!/usr/bin/env node
/**
 * Fails when a hex colour literal appears in `src/` outside the two token files
 * (BLU-004 §7, AGT-002-FE §8: "Tokens only"). Run by `npm run lint` and CI.
 *
 * Allowed: `src/styles/globals.css`, `src/lib/viz/tokens.ts`.
 * Scope: `src/` only (GOV-009 rule 1: never walk the whole repo).
 */
import { readdirSync, readFileSync } from "node:fs";
import { join, relative, sep } from "node:path";
import { fileURLToPath } from "node:url";

/** Files allowed to contain hex literals, relative to the frontend root, POSIX separators. */
export const ALLOWED_FILES = new Set(["src/styles/globals.css", "src/lib/viz/tokens.ts"]);

const SCANNED_EXTENSIONS = /\.(ts|tsx|css|js|jsx|mjs|html|json|svg)$/;
/** `#rgb`, `#rgba`, `#rrggbb`, `#rrggbbaa` not followed by more word characters. */
const HEX_LITERAL = /#(?:[0-9a-fA-F]{8}|[0-9a-fA-F]{6}|[0-9a-fA-F]{3,4})(?![\w-])/g;

/**
 * Returns `{ line, match }` for every hex literal in `text`.
 * @param {string} text
 * @returns {{ line: number; match: string }[]}
 */
export function findHexLiterals(text) {
  /** @type {{ line: number; match: string }[]} */
  const hits = [];
  const lines = text.split(/\r?\n/);
  lines.forEach((content, index) => {
    for (const match of content.matchAll(HEX_LITERAL)) {
      hits.push({ line: index + 1, match: match[0] });
    }
  });
  return hits;
}

/**
 * @param {string} dir
 * @returns {string[]}
 */
function listFiles(dir) {
  return readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const path = join(dir, entry.name);
    if (entry.isDirectory()) return listFiles(path);
    return SCANNED_EXTENSIONS.test(entry.name) ? [path] : [];
  });
}

/**
 * Scans `src/` under `root` and returns every violation as `path:line match`.
 * @param {string} root
 * @returns {string[]}
 */
export function checkHexColors(root) {
  /** @type {string[]} */
  const violations = [];
  for (const file of listFiles(join(root, "src"))) {
    const rel = relative(root, file).split(sep).join("/");
    if (ALLOWED_FILES.has(rel)) continue;
    for (const hit of findHexLiterals(readFileSync(file, "utf8"))) {
      violations.push(`${rel}:${String(hit.line)} ${hit.match}`);
    }
  }
  return violations;
}

const isMain = process.argv[1] !== undefined && fileURLToPath(import.meta.url) === process.argv[1];
if (isMain) {
  const root = fileURLToPath(new URL("..", import.meta.url));
  const violations = checkHexColors(root);
  if (violations.length > 0) {
    console.error("Hex colour literals are only allowed in globals.css and lib/viz/tokens.ts:");
    for (const v of violations) console.error(`  ${v}`);
    process.exit(1);
  }
  console.log("check-hex-colors: OK");
}
