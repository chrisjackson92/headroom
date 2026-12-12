/**
 * SPR-003-FE: Accounts with the net worth chart, Settings › Linked accounts, and the delete
 * account dialog, each with data (the routes spec covers the empty/error shells), checked with
 * axe in light and dark at 390 px and 1280 px (projects in playwright.config.ts).
 *
 * The API is stubbed with `page.route`; real Plaid Link needs a browser against a real backend
 * and is A-028's job.
 */
import { expect, type Page, test } from "@playwright/test";

import {
  fixtureAccount,
  fixtureConnection,
  fixtureHistory,
  fixtureNetWorth,
} from "../src/test/fixtures";

import { axeViolations } from "./support/a11y";
import { freezeClock } from "./support/clock";
import { mockSession, stubMe } from "./support/session";

const SCHEMES = ["light", "dark"] as const;

async function json(page: Page, pattern: RegExp, body: unknown): Promise<void> {
  await page.route(pattern, (route) =>
    route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify(body) }),
  );
}

async function stubApi(page: Page): Promise<void> {
  await json(page, /\/api\/accounts(\?.*)?$/, [
    fixtureAccount(),
    fixtureAccount({
      id: "0193f1b2-7c4e-7a10-8000-0000000000a2",
      name: "Plaid Credit Card",
      type: "credit",
      subtype: "credit card",
      classification: "liability",
      currentBalance: 410,
      mask: "3333",
    }),
  ]);
  await json(page, /\/api\/net-worth$/, fixtureNetWorth());
  await json(page, /\/api\/net-worth\/history(\?.*)?$/, fixtureHistory());
  await json(page, /\/api\/connections$/, [
    fixtureConnection(),
    fixtureConnection({
      id: "0193f1b2-7c4e-7a10-8000-0000000000c2",
      institutionName: "Second Platypus Bank",
      status: "reauthRequired",
      statusMessage: "Your bank needs you to sign in again.",
    }),
  ]);
  await json(page, /\/api\/me\/mfa$/, { enabled: false, recoveryCodesRemaining: 0 });
  await json(page, /\/api\/me\/security-events(\?.*)?$/, { items: [], nextCursor: null });
}

for (const colorScheme of SCHEMES) {
  test.describe(`${colorScheme} theme`, () => {
    test.beforeEach(async ({ page }) => {
      await freezeClock(page);
      await page.emulateMedia({ colorScheme, reducedMotion: "reduce" });
      await mockSession(page, stubMe());
      await stubApi(page);
    });

    test("Accounts: net worth, history chart, table view and groups are accessible", async ({
      page,
    }) => {
      await page.goto("/accounts");
      await expect(page.getByRole("heading", { level: 1, name: "Accounts" })).toBeVisible();
      await expect(page.getByTestId("stat-tile-value")).toContainText("$31,000.00");
      await expect(page.getByTestId("group-total-depository")).toContainText("$12,000.00");
      await expect(page.getByTestId("net-worth-history")).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);

      await page.getByTestId("net-worth-history-view-toggle").click();
      await expect(page.getByTestId("net-worth-history-table")).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);

      await page.getByTestId("history-view-split").click();
      await expect(page).toHaveURL(/view=split/);
      await expect(page.getByTestId("net-worth-history-table")).toContainText("Liabilities");
      expect(await axeViolations(page)).toEqual([]);
    });

    test("Accounts: a row's settings open and stay accessible", async ({ page }) => {
      await page.goto("/accounts");
      await page
        .getByText(/^Manage/)
        .first()
        .click();
      await expect(page.getByLabel("Counts toward net worth").first()).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);
    });

    test("Linked accounts: connections with a reconnect action are accessible", async ({
      page,
    }) => {
      await page.goto("/settings/connections");
      await expect(page.getByRole("heading", { level: 1, name: "Linked accounts" })).toBeVisible();
      await expect(page.getByRole("heading", { name: "Second Platypus Bank" })).toBeVisible();
      await expect(page.getByRole("button", { name: /Reconnect/ })).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);
    });

    test("The top bar says a connection needs reconnecting, and links to it", async ({ page }) => {
      await page.goto("/dashboard");
      const reconnect = page.getByTestId("sync-status-reconnect");
      await expect(reconnect).toContainText("Reconnect Second Platypus Bank");
      await expect(reconnect).toHaveAttribute(
        "href",
        "/settings/connections?reconnect=0193f1b2-7c4e-7a10-8000-0000000000c2",
      );
      expect(await axeViolations(page)).toEqual([]);
    });

    test("Delete account: the dialog is accessible and its button waits for the confirmation", async ({
      page,
    }) => {
      await page.goto("/settings/security");
      await page.getByTestId("delete-account-open").click();
      const dialog = page.getByTestId("delete-account-dialog");
      await expect(dialog).toBeVisible();
      await expect(page.getByTestId("delete-account-confirm")).toBeDisabled();
      await dialog.getByLabel("Your password").fill("a password");
      await dialog.getByLabel("Type DELETE to confirm").fill("DELETE");
      await expect(page.getByTestId("delete-account-confirm")).toBeEnabled();
      expect(await axeViolations(page)).toEqual([]);
    });
  });
}

test("a very long institution name never makes the page scroll sideways", async ({ page }) => {
  await freezeClock(page);
  await mockSession(page, stubMe());
  await stubApi(page);
  await json(page, /\/api\/connections$/, [
    fixtureConnection({
      status: "reauthRequired",
      institutionName:
        "The First National Cooperative Savings and Credit Union of Northern Platypusland",
    }),
  ]);
  for (const url of ["/dashboard", "/accounts", "/settings/connections", "/settings/security"]) {
    await page.goto(url);
    await expect(page.getByTestId("sync-status-reconnect")).toBeVisible();
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
    expect(overflow, `${url} overflows horizontally`).toBeLessThanOrEqual(0);
  }
});
