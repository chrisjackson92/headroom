import { mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";

import { afterEach, describe, expect, it } from "vitest";

import { checkDrift, SCHEMA_PATH } from "./check-api-drift.mjs";

const root = resolve(import.meta.dirname, "..");
const GENERATION_TIMEOUT_MS = 60_000;
let scratch: string | undefined;

afterEach(() => {
  if (scratch !== undefined) rmSync(scratch, { recursive: true, force: true });
  scratch = undefined;
});

describe("check-api-drift (BLU-004 §3.1)", () => {
  it("requires backend/openapi.json", () => {
    scratch = mkdtempSync(join(tmpdir(), "headroom-drift-"));
    const withoutBackend = join(scratch, "frontend");
    expect(() => checkDrift(withoutBackend)).toThrow("../backend/openapi.json not found");
  });

  it(
    "passes for the committed schema",
    () => {
      expect(checkDrift(root).ok).toBe(true);
    },
    GENERATION_TIMEOUT_MS,
  );

  it(
    "fails for a stale schema",
    () => {
      scratch = mkdtempSync(join(tmpdir(), "headroom-drift-"));
      const stale = join(scratch, "schema.d.ts");
      const committed = readFileSync(join(root, SCHEMA_PATH), "utf8");
      writeFileSync(stale, committed.replace('"/health/ready"', '"/health/readyz"'));
      expect(checkDrift(root, { schemaPath: stale }).ok).toBe(false);
    },
    GENERATION_TIMEOUT_MS,
  );
});
