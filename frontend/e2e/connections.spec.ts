/**
 * Connections E2E against the real API, PostgreSQL, Mailpit and the real Plaid Sandbox
 * (SPR-003-ARCH A-033; CON-002 section 3). Run with `npm run test:e2e:connections` (RUN-001,
 * "Connections E2E"). Nothing is mocked.
 *
 * One serial journey, because each step needs the one before it: register, confirm by mail, sign in,
 * link First Platypus Bank, sync, accounts and net worth show data, disconnect and keep history,
 * delete the account, and signing in again fails.
 *
 * It skips itself when no Plaid Sandbox keys are available (playwright.connections.config.ts), so CI,
 * which has none, stays green. Plaid cannot call a webhook on localhost, so the spec relies on the
 * sync the app triggers when the link is made. No test output includes a key; the config turns off
 * trace, video and screenshots.
 */
import { expect, test } from "@playwright/test";

import { credentialLengths } from "./support/db";
import { linkTo, waitForMail } from "./support/mailpit";
import { completeSandboxLink } from "./support/plaid-link";
import { newUser } from "./support/auth-api";

test.skip(
  process.env.E2E_PLAID_AVAILABLE !== "1",
  "No Plaid Sandbox keys (E2E_PLAID_CLIENT_ID / E2E_PLAID_SECRET or dotnet user-secrets): skipped.",
);

interface ConnectionBody {
  id: string;
  institutionName: string;
  status: string;
  accounts: { id: string; name: string }[];
}

test("link Plaid Sandbox, see accounts and net worth, disconnect keeping history, delete the account", async ({
  page,
}) => {
  const user = newUser();

  await test.step("register and confirm by mail", async () => {
    await page.goto("/register");
    await page.getByLabel("Your name").fill(user.displayName);
    await page.getByLabel("Email address").fill(user.email);
    await page.getByLabel("Password", { exact: true }).fill(user.password);
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(page.getByText("Didn’t get it?")).toBeVisible();
    const mail = await waitForMail(user.email, "/confirm-email");
    const link = linkTo(mail.text, "/confirm-email");
    await page.goto(`${link.pathname}${link.search}`);
    await expect(page.getByRole("link", { name: /sign in/i }).first()).toBeVisible();
  });

  await test.step("sign in", async () => {
    await page.goto("/login");
    await page.getByLabel("Email address").fill(user.email);
    await page.getByLabel("Password", { exact: true }).fill(user.password);
    await page.getByRole("button", { name: "Sign in" }).click();
    await expect(page).not.toHaveURL(/\/login/);
  });

  await test.step("link First Platypus Bank in the Plaid Sandbox", async () => {
    await page.goto("/settings/connections");
    await expect(page.getByText("No linked accounts yet")).toBeVisible();
    await completeSandboxLink(page);
  });

  let connection!: ConnectionBody;
  await test.step("the sync the app starts at link time completes", async () => {
    const list = page.getByRole("list", { name: "Linked accounts" });
    await expect(list.getByRole("heading", { name: "First Platypus Bank" })).toBeVisible({
      timeout: 60_000,
    });
    await expect(list.getByText(/Last synced/)).toBeVisible({ timeout: 120_000 });
    await expect(list.getByText("Plaid Checking ending 0000")).toBeVisible();
    const response = await page.request.get("/api/connections");
    expect(response.status()).toBe(200);
    const connections = (await response.json()) as ConnectionBody[];
    expect(connections).toHaveLength(1);
    const [first] = connections;
    if (first === undefined) throw new Error("unreachable: length asserted");
    connection = first;
    expect(connection.status).toBe("active");
    expect(connection.accounts.length).toBeGreaterThan(0);
  });

  await test.step("accounts and net worth show data", async () => {
    await page.goto("/accounts");
    await expect(page.getByTestId("net-worth-summary")).toBeVisible({ timeout: 30_000 });
    await expect(page.getByTestId("net-worth-assets")).not.toHaveText(/^\$?0(\.00)?$/);
    await expect(page.getByText("Plaid Checking").first()).toBeVisible();
    const worth = await page.request.get("/api/net-worth");
    expect(worth.status()).toBe(200);
    const body = (await worth.json()) as { assets: number; netWorth: number };
    expect(body.assets).toBeGreaterThan(0);
  });

  await test.step("disconnect, keeping history", async () => {
    await page.goto("/settings/connections");
    await page.getByTestId("disconnect-open").click();
    await expect(page.getByTestId("disconnect-mode-keepHistory")).toBeChecked();
    await page.getByTestId("disconnect-confirm").click();
    await expect(
      page.getByText("Disconnected First Platypus Bank. Your history is kept."),
    ).toBeVisible();
  });

  await test.step("history remains and the credential is gone", async () => {
    const response = await page.request.get("/api/connections");
    const connections = (await response.json()) as ConnectionBody[];
    expect(connections).toHaveLength(1);
    expect(connections[0]?.status).toBe("disconnected");

    const accounts = await page.request.get("/api/accounts");
    const names = ((await accounts.json()) as { name: string }[]).map((a) => a.name);
    expect(names).toContain("Plaid Checking");
    await page.goto("/accounts");
    await expect(page.getByText("Plaid Checking").first()).toBeVisible();

    // The API never returns the credential, so look at the column itself (best effort: needs docker).
    const stored = credentialLengths(user.email);
    if (stored === undefined) {
      test.info().annotations.push({
        type: "note",
        description: "credential column not checked (no docker)",
      });
    } else {
      expect(stored).toEqual([{ credential: 0, key: 0 }]);
    }
  });

  await test.step("delete the account with password and typed DELETE", async () => {
    await page.goto("/settings/security");
    await page.getByTestId("delete-account-open").click();
    await page.getByLabel("Your password").fill(user.password);
    await page.getByLabel("Type DELETE to confirm").fill("DELETE");
    await page.getByTestId("delete-account-confirm").click();
    await expect(page).toHaveURL(/\/(\?.*)?$/, { timeout: 30_000 });
    await expect(page).not.toHaveURL(/\/(app|settings|login)/);
  });

  await test.step("signing in again fails", async () => {
    await page.goto("/login");
    await page.getByLabel("Email address").fill(user.email);
    await page.getByLabel("Password", { exact: true }).fill(user.password);
    await page.getByRole("button", { name: "Sign in" }).click();
    await expect(page).toHaveURL(/\/login/);
    await expect(page.getByRole("button", { name: "Sign in" })).toBeVisible();
    expect(credentialLengths(user.email) ?? []).toEqual([]);
    const me = await page.request.get("/api/auth/me");
    expect(me.status()).toBe(401);
  });
});
