/**
 * Every BLU-004 §6.1 route renders its <h1>, with zero axe violations in light and dark, at
 * 390 px and 1280 px (projects in playwright.config.ts). SPR-001-FE T-013 acceptance.
 */
import { expect, test } from "@playwright/test";

import { NOT_FOUND_TITLE, PAGE_LIST, type PageEntry, pageUrl } from "../src/routes/route-manifest";

import { axeViolations } from "./support/a11y";
import { FROZEN_NOW, freezeClock } from "./support/clock";
import { mockSession, stubMe } from "./support/session";

const SCHEMES = ["light", "dark"] as const;
const NOT_FOUND_ENTRY: PageEntry = {
  path: "/does-not-exist",
  title: NOT_FOUND_TITLE,
  area: "public",
};

for (const colorScheme of SCHEMES) {
  test.describe(`${colorScheme} theme`, () => {
    test.beforeEach(async ({ page }) => {
      await freezeClock(page);
      await page.emulateMedia({ colorScheme, reducedMotion: "reduce" });
    });

    for (const entry of [...PAGE_LIST, NOT_FOUND_ENTRY]) {
      const url = pageUrl(entry);
      test(`${url} renders "${entry.title}" with no axe violations`, async ({ page }) => {
        // Public pages are visited anonymously; app pages as a signed-in (admin) user.
        await mockSession(page, entry.area === "public" ? null : stubMe({ isAdmin: true }));
        await page.goto(url);
        const heading = page.getByRole("heading", { level: 1 });
        await expect(heading).toHaveText(entry.title);
        await expect(heading).toHaveCount(1);
        await expect(page.getByRole("main")).toBeVisible();
        expect(await axeViolations(page)).toEqual([]);
      });
    }
  });
}

test("the frozen clock is in effect", async ({ page }) => {
  await mockSession(page, null);
  await freezeClock(page);
  await page.goto("/");
  expect(await page.evaluate(() => new Date().toISOString())).toBe(
    new Date(FROZEN_NOW).toISOString(),
  );
});

test("a stored dark preference overrides a light OS (data-theme)", async ({ page }) => {
  await mockSession(page);
  await page.emulateMedia({ colorScheme: "light" });
  await page.addInitScript(() => {
    window.localStorage.setItem("hr:theme", "dark");
  });
  await page.goto("/dashboard");
  await expect(page.locator("html")).toHaveAttribute("data-theme", "dark");
  const background = await page.evaluate(() => getComputedStyle(document.body).backgroundColor);
  expect(background).toBe("rgb(11, 11, 11)");
  expect(await axeViolations(page)).toEqual([]);
});
