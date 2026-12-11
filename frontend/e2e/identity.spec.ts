/**
 * Identity and security screens (SPR-002-FE) in their interesting states, with zero axe
 * violations in light and dark at 390 px and 1280 px. The API is stubbed with `page.route`
 * (the specs run against `vite preview`, which has no backend).
 */
import { expect, type Page, test } from "@playwright/test";

import { axeViolations } from "./support/a11y";
import { FROZEN_NOW } from "./support/clock";
import { mockSession, problemBody, stubMe } from "./support/session";

const SCHEMES = ["light", "dark"] as const;
const CODES = ["aaaaa-11111", "bbbbb-22222", "ccccc-33333", "ddddd-44444"];

async function json(page: Page, glob: string, body: unknown, status = 200): Promise<void> {
  await page.route(glob, (route) =>
    route.fulfill({ status, contentType: "application/json", body: JSON.stringify(body) }),
  );
}

async function problem(page: Page, glob: string, status: number, code: string): Promise<void> {
  await page.route(glob, (route) =>
    route.fulfill({
      status,
      contentType: "application/problem+json",
      body: JSON.stringify(problemBody(status, code)),
    }),
  );
}

const EVENTS = {
  items: [
    {
      id: "0193f1b2-7c4e-7a10-8000-000000000101",
      occurredAt: "2026-12-09T15:04:05Z",
      eventType: "loginAttempt",
      outcome: "success",
      ipAddress: "203.0.113.7",
      userAgent: "Firefox",
    },
    {
      id: "0193f1b2-7c4e-7a10-8000-000000000102",
      occurredAt: "2026-12-08T09:00:00Z",
      eventType: "loginAttempt",
      outcome: "failure",
      ipAddress: "198.51.100.4",
      userAgent: "Chrome",
    },
  ],
  nextCursor: "next",
};

for (const colorScheme of SCHEMES) {
  test.describe(`${colorScheme} theme`, () => {
    test.beforeEach(async ({ page }) => {
      await page.emulateMedia({ colorScheme, reducedMotion: "reduce" });
    });

    test("sign-in error summary has no axe violations", async ({ page }) => {
      await mockSession(page, null);
      await problem(page, "**/api/auth/login", 401, "invalid_credentials");
      await page.goto("/login");
      await page.getByLabel("Email").fill("ada@example.com");
      await page.getByLabel("Password", { exact: true }).fill("not the password");
      await page.getByRole("button", { name: "Sign in" }).click();
      await expect(page.getByTestId("error-summary")).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);
    });

    test("register with field errors has no axe violations", async ({ page }) => {
      await mockSession(page, null);
      await page.goto("/register");
      await page.getByRole("button", { name: "Create account" }).click();
      await expect(page.getByTestId("error-summary")).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);
    });

    test("security page with MFA on and history has no axe violations", async ({ page }) => {
      await mockSession(page, stubMe({ mfaEnabled: true }));
      await json(page, "**/api/me/mfa", { enabled: true, recoveryCodesRemaining: 8 });
      await json(page, "**/api/me/security-events*", EVENTS);
      await page.goto("/settings/security");
      await expect(page.getByTestId("security-events")).toBeVisible();
      await expect(page.getByTestId("mfa-enabled")).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);
    });

    test("MFA enrolment and the recovery codes dialog have no axe violations", async ({ page }) => {
      await mockSession(page);
      await json(page, "**/api/me/mfa", { enabled: false, recoveryCodesRemaining: 0 });
      await json(page, "**/api/me/security-events*", { items: [], nextCursor: null });
      await json(page, "**/api/me/mfa/setup", {
        sharedKey: "JBSWY3DPEHPK3PXP",
        authenticatorUri: "otpauth://totp/Headroom:ada?secret=JBSWY3DPEHPK3PXP&issuer=Headroom",
      });
      await json(page, "**/api/me/mfa/enable", { recoveryCodes: CODES });
      await page.goto("/settings/security");
      await page.getByTestId("mfa-start").click();
      await expect(page.getByTestId("mfa-qr")).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);

      await page.getByLabel("Authenticator code").fill("123456");
      await page.getByRole("button", { name: "Turn on two-step verification" }).click();
      await expect(page.getByTestId("recovery-codes-dialog")).toBeVisible();
      expect(await axeViolations(page)).toEqual([]);
    });

    test("the idle-timeout warning has no axe violations and can be dismissed", async ({
      page,
    }) => {
      await mockSession(page);
      await page.clock.install({ time: new Date(FROZEN_NOW) });
      await page.goto("/dashboard");
      await expect(page.getByTestId("app-shell")).toBeVisible();
      await page.clock.fastForward("28:30");
      const dialog = page.getByRole("alertdialog");
      await expect(dialog).toBeVisible();
      await expect(page.getByTestId("idle-stay")).toBeFocused();
      expect(await axeViolations(page)).toEqual([]);
      await page.getByTestId("idle-stay").click();
      await expect(dialog).toBeHidden();
    });
  });
}

test("an idle session ends on the sign-in page with an explanation", async ({ page }) => {
  await mockSession(page);
  await page.clock.install({ time: new Date(FROZEN_NOW) });
  await page.goto("/dashboard");
  await expect(page.getByTestId("app-shell")).toBeVisible();
  await page.clock.fastForward("31:00");
  await expect(page).toHaveURL(/\/login\?.*notice=idle/);
  await expect(page.getByText(/inactive for a while/)).toBeVisible();
});
