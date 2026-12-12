/**
 * A tiny cookie-aware client for `/api/auth` and `/api/me` used by the auth E2E suite to set up users and to
 * assert on raw responses. It keeps its own cookie jar because the session and antiforgery cookies are `Secure`
 * and the suite talks to the API over plain `http://localhost` (a browser treats localhost as secure; Node's
 * fetch does not).
 *
 * Each client sends its own `X-Forwarded-For` so the per-IP `auth` limiter (10 requests/minute, CON-001 §6)
 * never couples tests together. The API under test trusts only loopback as a proxy (see playwright.auth.config.ts).
 */
import { randomBytes, randomInt } from "node:crypto";

import { linkTo, waitForMail } from "./mailpit";
import { totp } from "./totp";

export const API_URL = process.env.E2E_API_URL ?? "http://localhost:5080";

/** A unique documentation-free client address per test, e.g. 10.23.200.9. */
export function randomClientIp(): string {
  return `10.${String(randomInt(1, 255))}.${String(randomInt(0, 256))}.${String(randomInt(1, 255))}`;
}

export interface TestUser {
  email: string;
  password: string;
  displayName: string;
}

export function newUser(): TestUser {
  const id = randomBytes(6).toString("hex");
  return {
    email: `e2e-${id}@example.com`,
    // 12-128 chars, no composition rules (CON-001 §2.5); random so it is never in the breached-password list.
    password: `Hr-${randomBytes(12).toString("base64url")}`,
    displayName: `E2E ${id}`,
  };
}

export interface ApiResult<T = unknown> {
  status: number;
  headers: Headers;
  body: T;
}

export class AuthApi {
  private readonly jar = new Map<string, string>();

  constructor(readonly clientIp: string = randomClientIp()) {}

  async send<T = unknown>(method: string, path: string, body?: unknown): Promise<ApiResult<T>> {
    if (method !== "GET" && !this.jar.has("XSRF-TOKEN")) await this.send("GET", "/api/auth/csrf");
    const headers: Record<string, string> = {
      "X-Forwarded-For": this.clientIp,
      Cookie: [...this.jar].map(([name, value]) => `${name}=${value}`).join("; "),
    };
    const xsrf = this.jar.get("XSRF-TOKEN");
    if (method !== "GET" && xsrf !== undefined) headers["X-XSRF-TOKEN"] = xsrf;
    if (body !== undefined) headers["Content-Type"] = "application/json";
    const response = await fetch(`${API_URL}${path}`, {
      method,
      headers,
      redirect: "manual",
      ...(body === undefined ? {} : { body: JSON.stringify(body) }),
    });
    for (const line of response.headers.getSetCookie()) this.store(line);
    const text = await response.text();
    return {
      status: response.status,
      headers: response.headers,
      body: (text === "" ? null : (JSON.parse(text) as unknown)) as T,
    };
  }

  private store(setCookie: string): void {
    const [pair = "", ...attributes] = setCookie.split(";").map((part) => part.trim());
    const separator = pair.indexOf("=");
    const name = pair.slice(0, separator);
    const value = pair.slice(separator + 1);
    const expired = attributes.some((a) => /^max-age=0$/i.test(a) || /^expires=.*1970/i.test(a));
    if (expired || value === "") this.jar.delete(name);
    else this.jar.set(name, value);
  }

  login(user: Pick<TestUser, "email" | "password">): Promise<ApiResult<LoginBody>> {
    return this.send<LoginBody>("POST", "/api/auth/login", {
      email: user.email,
      password: user.password,
    });
  }
}

export interface LoginBody {
  status?: string;
  code?: string;
  title?: string;
  detail?: string;
  traceId?: string;
}

/** Registers a user and confirms the address through the Mailpit link, exactly as a person would. */
export async function registerConfirmed(api: AuthApi, user: TestUser): Promise<void> {
  const registered = await api.send("POST", "/api/auth/register", {
    email: user.email,
    password: user.password,
    displayName: user.displayName,
    timeZone: "America/New_York",
  });
  if (registered.status !== 202) throw new Error(`register answered ${String(registered.status)}`);
  const mail = await waitForMail(user.email, "/confirm-email");
  const link = linkTo(mail.text, "/confirm-email");
  const confirmed = await api.send("POST", "/api/auth/confirm-email", {
    userId: link.searchParams.get("userId"),
    token: link.searchParams.get("token"),
  });
  if (confirmed.status !== 204)
    throw new Error(`confirm-email answered ${String(confirmed.status)}`);
}

/** Enrolls TOTP through the API and returns the shared key and the ten recovery codes. */
export async function enrollMfa(
  api: AuthApi,
): Promise<{ sharedKey: string; recoveryCodes: string[] }> {
  const setup = await api.send<{ sharedKey: string }>("POST", "/api/me/mfa/setup");
  if (setup.status !== 200) throw new Error(`mfa/setup answered ${String(setup.status)}`);
  const enabled = await api.send<{ recoveryCodes: string[] }>("POST", "/api/me/mfa/enable", {
    code: totp(setup.body.sharedKey),
  });
  if (enabled.status !== 200) throw new Error(`mfa/enable answered ${String(enabled.status)}`);
  return { sharedKey: setup.body.sharedKey, recoveryCodes: enabled.body.recoveryCodes };
}
