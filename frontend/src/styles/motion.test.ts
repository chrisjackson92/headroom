import { describe, expect, it } from "vitest";

import globalsCss from "@/styles/globals.css?raw";

import packageJson from "../../package.json";

/** BLU-006 §9: UI transitions take at most 200 ms. */
const MAX_MS = 200;

describe("enter/exit keyframes (EVO-003 item 3, BLU-006 §9)", () => {
  it.each(["hr-fade-in", "hr-fade-out", "hr-zoom-in", "hr-zoom-out"])(
    "%s is defined as keyframes and as a utility of at most 200 ms",
    (name) => {
      expect(globalsCss).toContain(`@keyframes ${name}`);
      const utility = new RegExp(`@utility ${name} \\{\\s*animation: ${name} (\\d+)ms (ease-\\w+)`);
      const match = utility.exec(globalsCss);
      expect(match).not.toBeNull();
      expect(Number(match?.[1])).toBeLessThanOrEqual(MAX_MS);
      expect(match?.[2]).toBe(name.endsWith("-in") ? "ease-out" : "ease-in");
    },
  );

  it("turns the animations off under prefers-reduced-motion", () => {
    const reduced = globalsCss.slice(globalsCss.indexOf("@media (prefers-reduced-motion: reduce)"));
    expect(reduced).toContain('[class*="hr-fade-"]');
    expect(reduced).toContain('[class*="hr-zoom-"]');
    expect(reduced).toContain("animation: none !important");
  });

  it("does not depend on tw-animate-css", () => {
    expect(globalsCss).not.toContain("tw-animate");
    expect(JSON.stringify(packageJson)).not.toContain("tw-animate-css");
  });
});
