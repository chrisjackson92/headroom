/**
 * Stubs the session bootstrap for E2E runs that have no backend (the specs run against
 * `vite preview`, which serves only the SPA). The shapes mirror CON-002 §1 (`MeDto`) and
 * CON-001 §3 (Problem Details); the unit tests check them against the generated types.
 *
 * Usage: `await mockSession(page)` (signed in) or `await mockSession(page, null)` (anonymous),
 * before `page.goto`.
 */
import type { Page } from "@playwright/test";

export interface StubMe {
  id: string;
  email: string;
  displayName: string;
  timeZone: string;
  isDemo: boolean;
  isAdmin: boolean;
  emailConfirmed: boolean;
  mfaEnabled: boolean;
  realLinkingEnabled: boolean;
  budgetWizardCompleted: boolean;
}

export function stubMe(overrides: Partial<StubMe> = {}): StubMe {
  return {
    id: "0193f1b2-7c4e-7a10-8000-0000000000aa",
    email: "ada@example.com",
    displayName: "Ada",
    timeZone: "America/New_York",
    isDemo: false,
    isAdmin: false,
    emailConfirmed: true,
    mfaEnabled: false,
    realLinkingEnabled: false,
    budgetWizardCompleted: true,
    ...overrides,
  };
}

export function problemBody(status: number, code: string, extra: object = {}): object {
  return {
    type: `https://headroom.app/errors/${code}`,
    title: code.replace(/_/g, " "),
    status,
    code,
    traceId: "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
    ...extra,
  };
}

/** `me` = a user, or `null` for anonymous (the API answers 401). */
export async function mockSession(page: Page, me: StubMe | null = stubMe()): Promise<void> {
  await page.route("**/api/auth/csrf", (route) => route.fulfill({ status: 204 }));
  await page.route("**/api/auth/me", (route) =>
    me === null
      ? route.fulfill({
          status: 401,
          contentType: "application/problem+json",
          body: JSON.stringify(problemBody(401, "unauthenticated")),
        })
      : route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify(me) }),
  );
  // The top bar's sync indicator asks for the connections on every app page. Answer "none" so
  // these specs stay hermetic (a real API on the dev port would answer 401 and end the stubbed
  // session). Specs that need connections register their own route afterwards, which wins.
  await page.route(/\/api\/connections$/, (route) =>
    route.fulfill({ status: 200, contentType: "application/json", body: "[]" }),
  );
}
