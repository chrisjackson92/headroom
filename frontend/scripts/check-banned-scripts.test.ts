import { spawnSync } from "node:child_process";
import { resolve } from "node:path";

import { describe, expect, it } from "vitest";

import { checkPackageFile, findBannedScripts } from "./check-banned-scripts.mjs";

const root = resolve(import.meta.dirname, "..");
const fixture = (name: string) => resolve(import.meta.dirname, "fixtures", name);

describe("check-banned-scripts (BLU-006 §13.1 caution 3)", () => {
  it("fails a package.json with an `impeccable live` script (fixture)", () => {
    expect(checkPackageFile(fixture("banned-live.package.json"))).toEqual([
      '"design": impeccable live mode is banned',
    ]);
  });

  it("fails a package.json with an `impeccable:*` script (fixture)", () => {
    expect(checkPackageFile(fixture("banned-namespace.package.json"))).toEqual([
      '"impeccable:detect": impeccable:* scripts are banned',
    ]);
  });

  it("allows the detector and unrelated uses of the word live", () => {
    expect(checkPackageFile(fixture("allowed.package.json"))).toEqual([]);
  });

  it.each(["impeccable live", "impeccable@4.13.2 live --port 3000", "impeccable --quiet live"])(
    "catches %j",
    (command) => {
      expect(findBannedScripts({ scripts: { x: command } })).toHaveLength(1);
    },
  );

  it("the CLI exits 1 on a banned fixture and 0 on the real package.json", () => {
    const script = resolve(import.meta.dirname, "check-banned-scripts.mjs");
    const bad = spawnSync(process.execPath, [script, fixture("banned-live.package.json")]);
    expect(bad.status).toBe(1);
    const good = spawnSync(process.execPath, [script], { cwd: root });
    expect(good.status).toBe(0);
  });
});
