/**
 * Drives Plaid Link in Sandbox with Plaid's public test credentials (user_good / pass_good, the pretend
 * "First Platypus Bank"). Link is a cross-origin iframe, so every step goes through a frame locator.
 * Steps follow the flow verified in A-028; Plaid changes Link's screens from time to time, so each step
 * waits on a specific control and fails with its name rather than sleeping.
 */
import { expect, type Page } from "@playwright/test";

const LINK_IFRAME = 'iframe[id^="plaid-link-iframe"]';
const SANDBOX_USERNAME = "user_good";
const SANDBOX_PASSWORD = "pass_good";

export async function completeSandboxLink(page: Page): Promise<void> {
  await page.getByTestId("link-sandbox-start").click();
  const link = page.frameLocator(LINK_IFRAME);

  await runStep(page, "skip the phone number", async () => {
    await link.getByRole("button", { name: /without phone number/i }).click({ timeout: 45_000 });
  });
  await runStep(page, "search the institution", async () => {
    await link.getByPlaceholder(/search/i).fill("First Platypus Bank", { timeout: 30_000 });
    await link.getByText("Multiple available").click({ timeout: 30_000 });
  });
  await runStep(page, "choose the plain (non-OAuth) institution", async () => {
    await expect(link.getByText(/associated institutions/)).toBeVisible({ timeout: 30_000 });
    // Heading, then the row for the plain institution (the OAuth variants have longer names).
    await link.getByText("First Platypus Bank", { exact: true }).nth(1).click({ timeout: 30_000 });
  });
  await runStep(page, "sign in to the bank", async () => {
    await link.getByLabel(/username/i).fill(SANDBOX_USERNAME, { timeout: 30_000 });
    await link.getByTestId("input-password").fill(SANDBOX_PASSWORD);
    await link
      .getByRole("button", { name: /submit|sign in|log in|continue/i })
      .first()
      .click();
  });
  await runStep(page, "confirm accounts and share data", async () => {
    // Account selection, consent and "share data" are all one primary button each; click until Link closes.
    const advance = link.getByRole("button", { name: /continue|allow|finish|done|share data/i });
    for (let screen = 0; screen < 8; screen++) {
      if ((await page.locator(LINK_IFRAME).count()) === 0) return;
      try {
        await advance.first().click({ timeout: 8_000 });
      } catch {
        if ((await page.locator(LINK_IFRAME).count()) === 0) return;
      }
    }
    await expect(page.locator(LINK_IFRAME)).toHaveCount(0, { timeout: 30_000 });
  });
}

async function runStep(page: Page, name: string, run: () => Promise<void>): Promise<void> {
  try {
    await run();
  } catch (error) {
    throw new Error(`Plaid Link step "${name}" failed at ${page.url()}`, { cause: error });
  }
}
