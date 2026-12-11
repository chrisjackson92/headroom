#!/usr/bin/env node
/**
 * Fails when package.json declares a banned Impeccable script (BLU-006 §13.1 caution 3):
 * - any script NAMED `impeccable:*`;
 * - any script whose command runs `impeccable live` (live mode is banned).
 *
 * Run by `npm run lint` and CI. Tested against fixtures in `scripts/fixtures/`.
 */
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { fileURLToPath } from "node:url";

const BANNED_NAME = /^impeccable:/i;
/** `impeccable live`, `npx impeccable live`, `impeccable --flag live`, `impeccable@1 live`. */
const BANNED_COMMAND = /\bimpeccable(?:@\S+)?(?:\s+-{1,2}\S+)*\s+live\b/i;

/**
 * Returns one message per banned script.
 * @param {{ scripts?: Record<string, string> }} pkg parsed package.json
 * @returns {string[]}
 */
export function findBannedScripts(pkg) {
  /** @type {string[]} */
  const problems = [];
  for (const [name, command] of Object.entries(pkg.scripts ?? {})) {
    if (BANNED_NAME.test(name)) problems.push(`"${name}": impeccable:* scripts are banned`);
    if (BANNED_COMMAND.test(command)) problems.push(`"${name}": impeccable live mode is banned`);
  }
  return problems;
}

/**
 * @param {string} path
 * @returns {string[]}
 */
export function checkPackageFile(path) {
  return findBannedScripts(JSON.parse(readFileSync(path, "utf8")));
}

const isMain = process.argv[1] !== undefined && fileURLToPath(import.meta.url) === process.argv[1];
if (isMain) {
  const target =
    process.argv[2] ?? resolve(fileURLToPath(new URL("..", import.meta.url)), "package.json");
  const problems = checkPackageFile(target);
  if (problems.length > 0) {
    console.error("Banned Impeccable scripts (BLU-006 §13.1):");
    for (const p of problems) console.error(`  ${p}`);
    process.exit(1);
  }
  console.log("check-banned-scripts: OK");
}
