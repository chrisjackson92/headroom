/**
 * Playwright configuration (BLU-004 §9, BLU-006 §13.3).
 *
 * - Projects: Chromium desktop (1280 px) and Chromium mobile (390 px, touch).
 * - Server: the production build via `vite preview`, so tests exercise what ships.
 *   In CI the workflow builds first; locally the web server builds on demand.
 * - Until the backend exists, specs need no API: guards are placeholders (SPR-001-FE T-013).
 */
import { defineConfig, devices } from "@playwright/test";

const PORT = 4173;
const BASE_URL = `http://localhost:${String(PORT)}`;
const isCI = process.env.CI !== undefined && process.env.CI !== "";
const PREVIEW = `npx vite preview --port ${String(PORT)} --strictPort`;

export default defineConfig({
  testDir: "./e2e",
  // auth.spec.ts and connections.spec.ts need the real backend: playwright.auth.config.ts (A-027) and
  // playwright.connections.config.ts (A-033, also needs real Plaid Sandbox keys).
  testIgnore: /(auth|connections)\.spec\.ts$/,
  fullyParallel: true,
  forbidOnly: isCI,
  retries: isCI ? 1 : 0,
  reporter: isCI ? [["list"], ["html", { open: "never" }]] : "list",
  use: {
    baseURL: BASE_URL,
    trace: "retain-on-failure",
  },
  projects: [
    {
      name: "chromium-desktop",
      // Layout-specific specs are tagged @desktop / @mobile instead of being skipped (GOV-003 §18).
      grepInvert: /@mobile/,
      use: { ...devices["Desktop Chrome"], viewport: { width: 1280, height: 800 } },
    },
    {
      name: "chromium-mobile",
      grepInvert: /@desktop/,
      use: {
        ...devices["Desktop Chrome"],
        viewport: { width: 390, height: 844 },
        isMobile: true,
        hasTouch: true,
      },
    },
  ],
  webServer: {
    command: isCI ? PREVIEW : `npm run build && ${PREVIEW}`,
    url: BASE_URL,
    reuseExistingServer: !isCI,
    timeout: 120_000,
  },
});
