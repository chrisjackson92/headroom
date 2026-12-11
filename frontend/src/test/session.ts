/**
 * Session fixtures and handlers for tests: a `MeDto` and the two bootstrap routes
 * (`GET /api/auth/csrf`, `GET /api/auth/me`), typed from `schema.d.ts`.
 *
 * @example
 * ```ts
 * server.use(...mockSession(fixtureMe({ isAdmin: true })));
 * server.use(...mockSession(null)); // anonymous: /me answers 401
 * ```
 */
import type { MeDto } from "@/lib/api/types";

import { mockProblem, mockRoute, problem } from "./msw-typed";

export function fixtureMe(overrides: Partial<MeDto> = {}): MeDto {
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

/** Handlers for the bootstrap: the csrf cookie route and `me` (`null` = anonymous, 401). */
export function mockSession(me: MeDto | null) {
  return [
    mockRoute("get", "/api/auth/csrf", 204, null),
    me === null
      ? mockProblem("get", "/api/auth/me", problem(401, "unauthenticated"))
      : mockRoute("get", "/api/auth/me", 200, me),
  ];
}
