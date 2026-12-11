#!/usr/bin/env node
/**
 * Fails when `src/lib/api/schema.d.ts` is not exactly what `openapi-typescript` generates from
 * the current OpenAPI document (BLU-004 §3.1, GOV-008 §6: "CI fails if the generated types are
 * out of date").
 *
 * Source selection:
 * - `../backend/openapi.json` when it exists (the backend's committed document; `npm run gen:api`).
 * - Otherwise the bootstrap fixture `src/test/fixtures/openapi.bootstrap.json`
 *   (`npm run gen:api:bootstrap`), until SPR-001-BE T-007 merges.
 */
import { spawnSync } from "node:child_process";
import { existsSync, mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

export const BACKEND_SPEC = "../backend/openapi.json";
export const BOOTSTRAP_SPEC = "src/test/fixtures/openapi.bootstrap.json";
export const SCHEMA_PATH = "src/lib/api/schema.d.ts";

/**
 * Picks the OpenAPI document to generate from.
 * @param {string} root frontend directory
 * @returns {{ spec: string; script: string }}
 */
export function selectSource(root) {
  if (existsSync(resolve(root, BACKEND_SPEC))) return { spec: BACKEND_SPEC, script: "gen:api" };
  return { spec: BOOTSTRAP_SPEC, script: "gen:api:bootstrap" };
}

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
 * Compares the committed schema with a fresh generation.
 * @param {string} root
 * @param {{ spec?: string; schemaPath?: string }} [options]
 * @returns {{ ok: boolean; spec: string; script: string }}
 */
export function checkDrift(root, options = {}) {
  const source = selectSource(root);
  const spec = options.spec ?? source.spec;
  const schemaPath = resolve(root, options.schemaPath ?? SCHEMA_PATH);
  const committed = existsSync(schemaPath)
    ? readFileSync(schemaPath, "utf8").replace(/\r\n/g, "\n")
    : "";
  return { ok: committed === generate(root, spec), spec, script: source.script };
}

const isMain = process.argv[1] !== undefined && fileURLToPath(import.meta.url) === process.argv[1];
if (isMain) {
  const root = fileURLToPath(new URL("..", import.meta.url));
  const { ok, spec, script } = checkDrift(root);
  if (!ok) {
    console.error(`${SCHEMA_PATH} is stale relative to ${spec}. Run \`npm run ${script}\`.`);
    process.exit(1);
  }
  console.log(`check-api-drift: OK (${spec})`);
}
