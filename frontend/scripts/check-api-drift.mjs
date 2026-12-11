#!/usr/bin/env node
/**
 * Fails when `src/lib/api/schema.d.ts` is not exactly what `openapi-typescript` generates from
 * the backend's committed `../backend/openapi.json` (BLU-004 §3.1, GOV-008 §6: "CI fails if the
 * generated types are out of date"). Regenerate with `npm run gen:api`.
 */
import { spawnSync } from "node:child_process";
import { existsSync, mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

export const BACKEND_SPEC = "../backend/openapi.json";
export const SCHEMA_PATH = "src/lib/api/schema.d.ts";

/**
 * Generates types for `spec` into a temp file and returns them (LF line endings).
 * @param {string} root
 * @param {string} spec path relative to root
 * @returns {string}
 */
export function generate(root, spec) {
  const dir = mkdtempSync(join(tmpdir(), "headroom-gen-api-"));
  const out = join(dir, "schema.d.ts");
  try {
    const cli = resolve(root, "node_modules/openapi-typescript/bin/cli.js");
    const result = spawnSync(process.execPath, [cli, spec, "-o", out], {
      cwd: root,
      encoding: "utf8",
      timeout: 60_000,
    });
    if (result.status !== 0) {
      throw new Error(`openapi-typescript failed: ${result.stderr || result.stdout}`);
    }
    return readFileSync(out, "utf8").replace(/\r\n/g, "\n");
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}

/**
 * Compares the committed schema with a fresh generation. Throws when the backend document is
 * missing.
 * @param {string} root
 * @param {{ schemaPath?: string }} [options]
 * @returns {{ ok: boolean }}
 */
export function checkDrift(root, options = {}) {
  if (!existsSync(resolve(root, BACKEND_SPEC))) {
    throw new Error(`${BACKEND_SPEC} not found. Build backend/src/Headroom.Api to generate it.`);
  }
  const schemaPath = resolve(root, options.schemaPath ?? SCHEMA_PATH);
  const committed = existsSync(schemaPath)
    ? readFileSync(schemaPath, "utf8").replace(/\r\n/g, "\n")
    : "";
  return { ok: committed === generate(root, BACKEND_SPEC) };
}

const isMain = process.argv[1] !== undefined && fileURLToPath(import.meta.url) === process.argv[1];
if (isMain) {
  const root = fileURLToPath(new URL("..", import.meta.url));
  if (!checkDrift(root).ok) {
    console.error(`${SCHEMA_PATH} is stale relative to ${BACKEND_SPEC}. Run \`npm run gen:api\`.`);
    process.exit(1);
  }
  console.log(`check-api-drift: OK (${BACKEND_SPEC})`);
}
