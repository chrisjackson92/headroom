/**
 * Playwright configuration for the connections suite against the REAL backend AND the real Plaid Sandbox
 * (SPR-003-ARCH A-033). Same stack as playwright.auth.config.ts (docker-compose.e2e.yml: PostgreSQL + Mailpit,
 * API, `vite preview` proxying /api), plus real Plaid Sandbox keys.
 *
 * Keys: `E2E_PLAID_CLIENT_ID` / `E2E_PLAID_SECRET`, or the developer's `dotnet user-secrets` (see
 * e2e/support/plaid-keys.ts). Without keys nothing is started and the spec skips itself, so a runner with no
 * keys (CI) stays green. The keys go only to the API process's environment; the config sets
 * `E2E_PLAID_AVAILABLE=1` (a flag, not a key) so workers know whether to run.
 *
 * Secret hygiene: trace, video and screenshots are off, the API's output is discarded, and the reporter is
 * `list`. The Plaid webhook cannot reach localhost, so the spec relies on the sync the app runs at link time.
 *
 * Environment (same as the auth config): E2E_PG_PASSWORD (required with keys), E2E_PG_PORT 5432,
 * E2E_SMTP_PORT 1025, E2E_MAILPIT_PORT 8025, E2E_API_PORT 5080, E2E_WEB_PORT 4173, E2E_NO_BUILD=1,
 * E2E_PG_CONTAINER (default headroom-e2e-postgres-1, used to check the credential column).
 */
import { randomBytes } from "node:crypto";

import { defineConfig, devices } from "@playwright/test";

import { readPlaidSandboxKeys } from "./e2e/support/plaid-keys";

const env = (name: string, fallback: string): string => process.env[name] ?? fallback;

// Workers re-evaluate this file; the flag set by the main process spares them a second lookup.
const keys = process.env.E2E_PLAID_AVAILABLE === "1" ? undefined : readPlaidSandboxKeys();
if (keys !== undefined) process.env.E2E_PLAID_AVAILABLE = "1";
const available = process.env.E2E_PLAID_AVAILABLE === "1";

const apiPort = env("E2E_API_PORT", "5080");
const webPort = env("E2E_WEB_PORT", "4173");
const apiUrl = `http://localhost:${apiPort}`;
const webUrl = `http://localhost:${webPort}`;
const noBuild = env("E2E_NO_BUILD", "") !== "";

process.env.E2E_API_URL = apiUrl;
process.env.E2E_MAILPIT_URL = `http://127.0.0.1:${env("E2E_MAILPIT_PORT", "8025")}`;

function webServers() {
  if (keys === undefined) return []; // no keys (or a worker): the main process owns the servers
  const password = process.env.E2E_PG_PASSWORD;
  if (password === undefined || password === "") {
    throw new Error("E2E_PG_PASSWORD is required (see docker-compose.e2e.yml).");
  }
  const apiEnv: Record<string, string> = {
    ASPNETCORE_ENVIRONMENT: "Development",
    ASPNETCORE_URLS: apiUrl,
    ConnectionStrings__Headroom: `Host=127.0.0.1;Port=${env("E2E_PG_PORT", "5432")};Database=headroom;Username=headroom;Password=${password}`,
    Crypto__LocalDevKek: randomBytes(32).toString("base64"),
    Plaid__Sandbox__ClientId: keys.clientId,
    Plaid__Sandbox__Secret: keys.secret,
    // Plaid cannot reach localhost; the webhook URL only has to be well-formed.
    Plaid__WebhookUrl: "https://e2e.invalid/api/webhooks/plaid",
    Email__Provider: "smtp",
    Email__SmtpHost: "127.0.0.1",
    Email__SmtpPort: env("E2E_SMTP_PORT", "1025"),
    App__PublicBaseUrl: webUrl,
  };
  return [
    {
      command: noBuild
        ? "dotnet run --project ../backend/src/Headroom.Api -c Release --no-build --no-launch-profile"
        : "dotnet run --project ../backend/src/Headroom.Api --no-launch-profile",
      env: apiEnv,
      url: `${apiUrl}/health/ready`,
      reuseExistingServer: false,
      timeout: 240_000,
      stdout: "ignore" as const,
      stderr: "ignore" as const,
    },
    {
      command: `${noBuild ? "" : "npm run build && "}npx vite preview --port ${webPort} --strictPort`,
      env: { HEADROOM_API_ORIGIN: apiUrl },
      url: webUrl,
      reuseExistingServer: false,
      timeout: 180_000,
    },
  ];
}

export default defineConfig({
  testDir: "./e2e",
  testMatch: /connections\.spec\.ts$/,
  fullyParallel: false,
  retries: 0,
  workers: 1,
  timeout: 240_000,
  reporter: "list",
  use: {
    baseURL: webUrl,
    trace: "off",
    video: "off",
    screenshot: "off",
    // Tall enough that Plaid's sandbox panel never covers Link's buttons.
    viewport: { width: 1280, height: 1100 },
  },
  projects: [
    {
      name: "chromium",
      use: { ...devices["Desktop Chrome"], viewport: { width: 1280, height: 1100 } },
    },
  ],
  webServer: available ? webServers() : [],
});
