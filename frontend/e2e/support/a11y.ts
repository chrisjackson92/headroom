/**
 * Accessibility helper: runs axe-core against the current page with the WCAG 2.x A/AA rule
 * sets (GOV-003 §8.3: WCAG 2.2 AA) and returns a compact list of violations.
 *
 * Usage: `expect(await axeViolations(page)).toEqual([])`.
 */
import AxeBuilder from "@axe-core/playwright";
import type { Page } from "@playwright/test";

export const WCAG_TAGS = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"] as const;

export interface AxeViolationSummary {
  id: string;
  impact: string | null | undefined;
  targets: string[];
}

export async function axeViolations(page: Page): Promise<AxeViolationSummary[]> {
  const results = await new AxeBuilder({ page }).withTags([...WCAG_TAGS]).analyze();
  return results.violations.map((violation) => ({
    id: violation.id,
    impact: violation.impact,
    targets: violation.nodes.map((node) => node.target.join(" ")),
  }));
}
