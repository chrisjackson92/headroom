/**
 * Playwright configuration for the auth suite against the REAL backend (SPR-002-ARCH A-027).
 *
 * Unlike playwright.config.ts (SPA only, API stubbed), this starts the API and the built SPA (`vite preview`,
 * which proxies /api to the API, so the browser sees one origin as in production).
 * Services it expects, from docker-compose.e2e.yml: PostgreSQL (migrated) and Mailpit.
 *
 * Environment (all have localhost defaults except the password):
 *   E2E_PG_PASSWORD  required, the throwaway database password
 *   E2E_PG_PORT      5432     E2E_SMTP_PORT 1025     E2E_MAILPIT_PORT 8025
 *   E2E_API_PORT     5080     E2E_WEB_PORT  4173
 *   E2E_NO_BUILD=1   skip building the API / SPA (CI builds them in earlier steps)
 */
import { randomBytes } from "node:crypto";

import { defineConfig, devices } from "@playwright/test";

const env = (name: string, fallback: string): string => process.env[name] ?? fallback;
const password = process.env.E2E_PG_PASSWORD;
if (password === undefined || password === "") {
  throw new Error("E2E_PG_PASSWORD is required (see docker-compose.e2e.yml).");
}

const apiPort = env("E2E_API_PORT", "5080");
const webPort = env("E2E_WEB_PORT", "4173");
const apiUrl = `http://localhost:${apiPort}`;
const webUrl = `http://localhost:${webPort}`;
const noBuild = env("E2E_NO_BUILD", "") !== "";
const isCI = env("CI", "") !== "";

// Exposed to the spec's helpers (workers inherit the environment).
process.env.E2E_API_URL = apiUrl;
process.env.E2E_MAILPIT_URL = `http://127.0.0.1:${env("E2E_MAILPIT_PORT", "8025")}`;

const apiEnv: Record<string, string> = {
  ASPNETCORE_ENVIRONMENT: "Development",
  ASPNETCORE_URLS: apiUrl,
  ConnectionStrings__Headroom: `Host=127.0.0.1;Port=${env("E2E_PG_PORT", "5432")};Database=headroom;Username=headroom;Password=${password}`,
  // A throwaway key for this run only; the database is a throwaway too.
  Crypto__LocalDevKek: randomBytes(32).toString("base64"),
  // The API refuses to start without Plaid Sandbox keys (EVO-004). These are inert placeholders: the auth suite
  // never links an account, so Plaid is never called. Never put real keys here.
  Plaid__Sandbox__ClientId: "e2e-placeholder",
  Plaid__Sandbox__Secret: "e2e-placeholder",
  Plaid__WebhookUrl: "https://e2e.invalid/api/webhooks/plaid",
  Email__Provider: "smtp",
  Email__SmtpHost: "127.0.0.1",
  Email__SmtpPort: env("E2E_SMTP_PORT", "1025"),
  // Mail links must open the SPA under test.
  App__PublicBaseUrl: webUrl,
  // Trust only loopback so each test can present its own X-Forwarded-For (keeps the 10/min per-IP limiter
  // from coupling tests). Production trusts only the ingress network (CON-001 §2.6).
  Security__TrustedProxyNetworks__0: "127.0.0.1/32",
  Security__TrustedProxyNetworks__1: "::1/128",
};

export default defineConfig({
  testDir: "./e2e",
  testMatch: /auth\.spec\.ts$/,
  fullyParallel: true,
  forbidOnly: isCI,
  retries: 0, // a retry could mask a lockout/ordering bug; the suite must pass first time
  workers: 2,
  timeout: 60_000,
  reporter: isCI ? [["list"], ["html", { open: "never" }]] : "list",
  use: { baseURL: webUrl, trace: "retain-on-failure" },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
  webServer: [
    {
      command: noBuild
        ? "dotnet run --project ../backend/src/Headroom.Api -c Release --no-build --no-launch-profile"
        : "dotnet run --project ../backend/src/Headroom.Api --no-launch-profile",
      env: apiEnv,
      url: `${apiUrl}/health/ready`,
      reuseExistingServer: false,
      timeout: 240_000,
      stdout: "ignore",
      stderr: "pipe",
    },
    {
      command: `${noBuild ? "" : "npm run build && "}npx vite preview --port ${webPort} --strictPort`,
      env: { HEADROOM_API_ORIGIN: apiUrl },
      url: webUrl,
      reuseExistingServer: false,
      timeout: 180_000,
    },
  ],
});
