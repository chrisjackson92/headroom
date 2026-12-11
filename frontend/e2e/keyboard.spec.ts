/**
 * Keyboard-only use (SPR-001-FE T-013 acceptance; WCAG 2.4.1, 2.4.3, 2.4.7, 2.4.11):
 * - the skip link is the first stop and moves focus to main content;
 * - tab order follows visual order;
 * - focus is visible and moves to the page <h1> after navigation.
 */
import { expect, type Page, test } from "@playwright/test";

import { mockSession } from "./support/session";

/** Navigates and waits for the lazily loaded page, so the first Tab lands in the app. */
async function open(page: Page, url: string): Promise<void> {
  await mockSession(page);
  await page.goto(url);
  await expect(page.getByRole("heading", { level: 1 })).toBeVisible();
}

/** Presses Tab `count` times and returns the `data-testid` (or tag) of each focused element. */
async function tabSequence(page: Page, count: number): Promise<string[]> {
  const stops: string[] = [];
  for (let i = 0; i < count; i += 1) {
    await page.keyboard.press("Tab");
    stops.push(
      await page.evaluate(() => {
        const el = document.activeElement;
        return el?.getAttribute("data-testid") ?? el?.tagName.toLowerCase() ?? "none";
      }),
    );
  }
  return stops;
}

async function focusedBox(page: Page): Promise<{ x: number; y: number }> {
  const box = await page.locator(":focus").boundingBox();
  if (box === null) throw new Error("Focused element has no box (hidden?)");
  return { x: box.x, y: box.y };
}

test("skip link is the first tab stop, is visible when focused, and reaches main", async ({
  page,
}) => {
  await open(page, "/does-not-exist");
  await page.keyboard.press("Tab");
  const skip = page.getByTestId("skip-link");
  await expect(skip).toBeFocused();
  await expect(skip).toBeVisible();
  await page.keyboard.press("Enter");
  await expect(page.getByRole("main")).toBeFocused();
  await page.keyboard.press("Tab");
  await expect(page.getByTestId("not-found-home")).toBeFocused();
});

test("focus ring is a visible 2px outline (BLU-006 §11)", async ({ page }) => {
  await open(page, "/dashboard");
  await page.keyboard.press("Tab");
  await page.keyboard.press("Tab");
  const outline = await page.evaluate(() => {
    const el = document.activeElement;
    if (el === null) return "";
    const style = getComputedStyle(el);
    return `${style.outlineStyle} ${style.outlineWidth}`;
  });
  expect(outline).toBe("solid 2px");
});

test.describe("desktop tab order @desktop", () => {
  test("skip link → brand → sidebar items top to bottom → settings", async ({ page }) => {
    await open(page, "/dashboard");
    const stops = await tabSequence(page, 10);
    expect(stops).toEqual([
      "skip-link",
      "sidebar-brand",
      "nav-dashboard",
      "nav-transactions",
      "nav-budget",
      "nav-goals",
      "nav-reports",
      "nav-accounts",
      "nav-recurring",
      "nav-settings",
    ]);
  });

  test("each sidebar stop is below the previous one", async ({ page }) => {
    await open(page, "/dashboard");
    await page.keyboard.press("Tab");
    await page.keyboard.press("Tab");
    let previous = await focusedBox(page);
    for (let i = 0; i < 8; i += 1) {
      await page.keyboard.press("Tab");
      const current = await focusedBox(page);
      expect(current.y).toBeGreaterThan(previous.y);
      previous = current;
    }
  });
});

test.describe("mobile tab order @mobile", () => {
  test("skip link → top bar brand → bottom tabs left to right", async ({ page }) => {
    await open(page, "/dashboard");
    const stops = await tabSequence(page, 8);
    expect(stops).toEqual([
      "skip-link",
      "top-bar-brand",
      "user-menu-trigger",
      "tab-nav-dashboard",
      "tab-nav-transactions",
      "tab-nav-budget",
      "tab-nav-reports",
      "tab-more",
    ]);
  });

  test("bottom tabs run left to right", async ({ page }) => {
    await open(page, "/dashboard");
    await tabSequence(page, 3);
    let previous = await focusedBox(page);
    for (let i = 0; i < 4; i += 1) {
      await page.keyboard.press("Tab");
      const current = await focusedBox(page);
      expect(current.x).toBeGreaterThan(previous.x);
      previous = current;
    }
  });

  test("tab targets are at least 44 px (BLU-006 §3)", async ({ page }) => {
    await open(page, "/dashboard");
    for (const id of ["tab-nav-dashboard", "tab-nav-budget", "tab-more"]) {
      const box = await page.getByTestId(id).boundingBox();
      expect(box?.width).toBeGreaterThanOrEqual(44);
      expect(box?.height).toBeGreaterThanOrEqual(44);
    }
  });
});

test("focus moves to the new page heading after keyboard navigation", async ({
  page,
  isMobile,
}) => {
  await open(page, "/dashboard");
  const target = isMobile ? "tab-nav-reports" : "nav-reports";
  await page.getByTestId(target).focus();
  await page.keyboard.press("Enter");
  const heading = page.getByRole("heading", { level: 1, name: "Reports" });
  await expect(heading).toBeFocused();
  await expect(page).toHaveTitle("Reports · Headroom");
});
