#!/usr/bin/env node
/**
 * Runs the date/money unit tests once per time zone (SPR-001-FE T-014, BLU-004 §9).
 *
 * For each zone it first proves Node honours `TZ` on this platform (the resolved zone must
 * match), then runs Vitest with that `TZ`. Any failure fails the script.
 */
import { spawnSync } from "node:child_process";
import { resolve } from "node:path";
import { fileURLToPath } from "node:url";

export const TIME_ZONES = ["America/Los_Angeles", "Pacific/Auckland", "Asia/Tokyo", "UTC"];
const TEST_FILES = ["src/lib/dates.test.ts", "src/lib/money.test.ts", "src/components/domain"];
const TIMEOUT_MS = 300_000;

const root = fileURLToPath(new URL("..", import.meta.url));
const vitest = resolve(root, "node_modules/vitest/vitest.mjs");

/**
 * @param {string} timeZone
 * @returns {boolean}
 */
function runZone(timeZone) {
  const env = { ...process.env, TZ: timeZone };
  const probe = spawnSync(
    process.execPath,
    ["-e", "process.stdout.write(Intl.DateTimeFormat().resolvedOptions().timeZone)"],
    { env, encoding: "utf8" },
  );
  if (probe.stdout !== timeZone) {
    console.error(`TZ=${timeZone} was not honoured (resolved: ${probe.stdout}).`);
    return false;
  }
  console.log(`\n── TZ=${timeZone} ──`);
  const run = spawnSync(process.execPath, [vitest, "run", "--project", "unit", ...TEST_FILES], {
    cwd: root,
    env,
    stdio: "inherit",
    timeout: TIMEOUT_MS,
  });
  return run.status === 0;
}

const failed = TIME_ZONES.filter((zone) => !runZone(zone));
if (failed.length > 0) {
  console.error(`Time-zone tests failed in: ${failed.join(", ")}`);
  process.exit(1);
}
console.log(`\nrun-tz-tests: OK (${TIME_ZONES.join(", ")})`);
