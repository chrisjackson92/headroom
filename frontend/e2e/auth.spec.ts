/**
 * Auth E2E against the real API, PostgreSQL and Mailpit (SPR-002-ARCH A-027; CON-001 §2).
 * Run with `npm run test:e2e:auth` after starting docker-compose.e2e.yml and migrating the database
 * (RUN-001, "Auth E2E"). Nothing here is mocked. There are no sleeps: every wait is a Playwright
 * assertion or a poll on Mailpit.
 *
 * Each test owns a fresh user and a fresh client IP (X-Forwarded-For, trusted from loopback only in this
 * setup), so tests are independent and the per-IP limiter never couples them.
 */
import { expect, type Page, test } from "@playwright/test";

import {
  AuthApi,
  enrollMfa,
  type LoginBody,
  newUser,
  randomClientIp,
  registerConfirmed,
} from "./support/auth-api";
import { linkTo, waitForMail } from "./support/mailpit";
import { base32Decode, totp, totpAtOffset, totpFromKey } from "./support/totp";

const LOCKOUT_THRESHOLD = 5; // CON-001 §2.4
const WRONG_PASSWORD = "definitely-not-the-password-1";

/** Strips the one field that legitimately differs between two responses. */
function withoutTrace(body: LoginBody | null): Omit<LoginBody, "traceId"> | null {
  if (body === null) return null;
  const rest = { ...body };
  delete rest.traceId;
  return rest;
}

function headerNames(headers: Headers): string[] {
  const names: string[] = [];
  headers.forEach((_value, name) => names.push(name));
  return names.sort();
}

async function fillLogin(page: Page, email: string, password: string): Promise<void> {
  await page.getByLabel("Email address").fill(email);
  await page.getByLabel("Password", { exact: true }).fill(password);
  await page.getByRole("button", { name: "Sign in" }).click();
}

test("RFC 6238 helper matches the Appendix B SHA-1 vectors", () => {
  const key = Buffer.from("12345678901234567890", "ascii");
  const vectors: [number, string][] = [
    [59, "287082"],
    [1111111109, "081804"],
    [1234567890, "005924"],
    [2000000000, "279037"],
  ];
  for (const [seconds, expected] of vectors) {
    expect(totpFromKey(key, seconds * 1000)).toBe(expected);
  }
  expect(base32Decode("gezd gnbv gy3t qojq").toString("ascii")).toBe("1234567890");
});

test("register, confirm by mail, sign in, enrol MFA, sign out, sign in with MFA", async ({
  page,
  context,
}) => {
  const user = newUser();
  await context.setExtraHTTPHeaders({ "X-Forwarded-For": randomClientIp() });

  await test.step("register in the UI", async () => {
    await page.goto("/register");
    await page.getByLabel("Your name").fill(user.displayName);
    await page.getByLabel("Email address").fill(user.email);
    await page.getByLabel("Password", { exact: true }).fill(user.password);
    await page.getByRole("button", { name: "Create account" }).click();
    await expect(page.getByText("Didn’t get it?")).toBeVisible();
  });

  await test.step("an unconfirmed account cannot sign in", async () => {
    await page.goto("/login");
    await fillLogin(page, user.email, user.password);
    await expect(page).toHaveURL(/\/login/);
    await expect(page.getByRole("button", { name: "Sign in" })).toBeVisible();
  });

  await test.step("confirm through the link in Mailpit", async () => {
    const mail = await waitForMail(user.email, "/confirm-email");
    const link = linkTo(mail.text, "/confirm-email");
    await page.goto(`${link.pathname}${link.search}`);
    await expect(page.getByTestId("confirm-success")).toBeVisible();
  });

  await test.step("sign in without MFA lands in the app", async () => {
    await page.goto("/login");
    await fillLogin(page, user.email, user.password);
    await expect(page).toHaveURL(/\/dashboard/);
  });

  let sharedKey = "";
  await test.step("enrol an authenticator", async () => {
    await page.goto("/settings/security");
    await page.getByTestId("mfa-start").click();
    const keyText = await page.getByTestId("mfa-shared-key").innerText();
    sharedKey = keyText.trim();
    await page.getByLabel("Authenticator code").fill(totp(sharedKey));
    await page.getByRole("button", { name: "Turn on two-step verification" }).click();
    const codes = page.getByTestId("recovery-codes-list").getByRole("listitem");
    await expect(codes).toHaveCount(10);
    await page.getByRole("button", { name: "I’ve saved these codes" }).click();
    await expect(page.getByTestId("mfa-enabled")).toBeVisible();
  });

  await test.step("sign out", async () => {
    await page.getByTestId("user-menu-trigger").click();
    await page.getByTestId("user-menu-signout").click();
    await expect(page).toHaveURL(/\/login/);
    await page.goto("/dashboard");
    await expect(page).toHaveURL(/\/login/);
  });

  await test.step("password alone now asks for the second step", async () => {
    await fillLogin(page, user.email, user.password);
    await expect(page).toHaveURL(/\/login\/mfa/);
    // The enrolment code was consumed (replay protection), so use the next window's code (within tolerance).
    await page.getByLabel("Authenticator code").fill(totpAtOffset(sharedKey, 1));
    await page.getByRole("button", { name: "Continue" }).click();
    await expect(page).toHaveURL(/\/dashboard/);
  });
});

test("lockout: five failures, generic answers, locked and unlocked look the same (CON-001 §2.4)", async ({
  page,
  context,
}) => {
  const user = newUser();
  const api = new AuthApi();
  await registerConfirmed(api, user);

  await test.step("the unknown-account answer is the reference shape", async () => {
    const unknown = await new AuthApi().login({ email: newUser().email, password: WRONG_PASSWORD });
    expect(unknown.status).toBe(401);
    expect(unknown.body.code).toBe("invalid_credentials");
  });

  const answers: Awaited<ReturnType<AuthApi["login"]>>[] = [];
  await test.step(`${String(LOCKOUT_THRESHOLD)} wrong passwords`, async () => {
    for (let i = 0; i < LOCKOUT_THRESHOLD; i++) {
      answers.push(await api.login({ email: user.email, password: WRONG_PASSWORD }));
    }
    for (const answer of answers) {
      expect(answer.status).toBe(401);
      expect(answer.body.code).toBe("invalid_credentials");
    }
  });

  await test.step("the account is now locked, and the right password is refused identically", async () => {
    const locked = await api.login(user);
    expect(locked.status).toBe(401);
    expect(withoutTrace(locked.body)).toEqual(withoutTrace(answers[0]?.body ?? null));
    // No signal that distinguishes locked from wrong-password: same headers, no Retry-After.
    expect(locked.headers.has("retry-after")).toBe(false);
    expect(locked.headers.get("content-type")).toBe(answers[0]?.headers.get("content-type"));
    expect(headerNames(locked.headers)).toEqual(headerNames(answers[0]?.headers ?? new Headers()));
  });

  await test.step("the owner is told by mail, with a reset link", async () => {
    const mail = await waitForMail(user.email, "/forgot-password");
    expect(mail.text).toContain("/forgot-password");
  });

  await test.step("the browser shows only the generic message", async () => {
    // A fresh IP and a different user so the UI path is not already locked.
    const other = newUser();
    await registerConfirmed(new AuthApi(), other);
    await context.setExtraHTTPHeaders({ "X-Forwarded-For": randomClientIp() });
    await page.goto("/login");
    for (let i = 0; i < 3; i++) {
      await fillLogin(page, other.email, WRONG_PASSWORD);
      await expect(page.getByTestId("error-summary")).toBeVisible();
    }
    await expect(
      page.getByText(/Too many failed attempts can temporarily lock an account/),
    ).toBeVisible();
    await expect(page.getByTestId("error-summary")).not.toContainText(/lock/i);
  });
});

test("a password reset clears the lockout", async ({ page, context }) => {
  const user = newUser();
  const api = new AuthApi();
  await registerConfirmed(api, user);
  for (let i = 0; i < LOCKOUT_THRESHOLD; i++) {
    const answer = await api.login({ email: user.email, password: WRONG_PASSWORD });
    expect(answer.status).toBe(401);
  }
  expect((await api.login(user)).status).toBe(401); // locked

  const newPassword = newUser().password;
  await context.setExtraHTTPHeaders({ "X-Forwarded-For": randomClientIp() });

  await test.step("request and follow the reset link", async () => {
    await page.goto("/forgot-password");
    await page.getByLabel("Email address").fill(user.email);
    await page.getByRole("button", { name: "Send reset link" }).click();
    const mail = await waitForMail(user.email, "/reset-password");
    const link = linkTo(mail.text, "/reset-password");
    await page.goto(`${link.pathname}${link.search}`);
    await page.getByLabel("New password").fill(newPassword);
    await page.getByRole("button", { name: "Save new password" }).click();
    await expect(page).toHaveURL(/\/login\?notice=password-reset/);
  });

  await test.step("the new password signs in at once; the old one does not", async () => {
    const fresh = new AuthApi();
    const old = await fresh.login(user);
    expect(old.status).toBe(401);
    const ok = await new AuthApi().login({ email: user.email, password: newPassword });
    expect(ok.status).toBe(200);
    expect(ok.body.status).toBe("signedIn");
  });
});

test("a recovery code signs in once and only once", async () => {
  const user = newUser();
  const api = new AuthApi();
  await registerConfirmed(api, user);
  expect((await api.login(user)).status).toBe(200);
  const { recoveryCodes } = await enrollMfa(api);
  expect(recoveryCodes).toHaveLength(10);

  const first = new AuthApi();
  const challenge = await first.login(user);
  expect(challenge.status).toBe(200);
  expect(challenge.body.status).toBe("mfaRequired");
  const signedIn = await first.send<LoginBody>("POST", "/api/auth/login/mfa", {
    recoveryCode: recoveryCodes[0],
  });
  expect(signedIn.status).toBe(200);
  expect(signedIn.body.status).toBe("signedIn");

  const second = new AuthApi();
  expect((await second.login(user)).body.status).toBe("mfaRequired");
  const reused = await second.send<LoginBody>("POST", "/api/auth/login/mfa", {
    recoveryCode: recoveryCodes[0],
  });
  expect(reused.status).toBe(401);
  expect(reused.body.code).toBe("invalid_credentials");
});

test("the recovery-code form works in the browser", async ({ page, context }) => {
  const user = newUser();
  const api = new AuthApi();
  await registerConfirmed(api, user);
  await api.login(user);
  const { recoveryCodes } = await enrollMfa(api);

  await context.setExtraHTTPHeaders({ "X-Forwarded-For": randomClientIp() });
  await page.goto("/login");
  await fillLogin(page, user.email, user.password);
  await expect(page).toHaveURL(/\/login\/mfa/);
  await page.getByRole("button", { name: "Use a recovery code instead" }).click();
  await page.getByLabel("Recovery code").fill(recoveryCodes[1] ?? "");
  await page.getByRole("button", { name: "Continue" }).click();
  await expect(page).toHaveURL(/\/dashboard/);
});
