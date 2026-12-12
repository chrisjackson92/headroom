/**
 * Vitest configuration.
 *
 * Projects:
 * - `unit`: jsdom + Testing Library + MSW (`npm run test`).
 * - `storybook`: every story rendered in headless Chromium; a11y violations fail
 *   (`npm run test-storybook`, BLU-006 §13.2).
 *
 * Coverage gate: ≥ 80% lines on `src/`, excluding generated and vendored code (BLU-004 §9).
 */
import { resolve } from "node:path";

import { storybookTest } from "@storybook/addon-vitest/vitest-plugin";
import { playwright } from "@vitest/browser-playwright";
import { defineConfig, mergeConfig } from "vitest/config";

import viteConfig from "./vite.config";

/** BLU-004 §9 coverage target (lines). */
const COVERAGE_LINES = 80;

export default mergeConfig(
  viteConfig,
  defineConfig({
    test: {
      projects: [
        {
          extends: true,
          test: {
            name: "unit",
            environment: "jsdom",
            setupFiles: ["./src/test/setup.ts"],
            include: [
              "src/**/*.test.{ts,tsx}",
              "scripts/**/*.test.ts",
              "eslint-rules/**/*.test.ts",
            ],
            restoreMocks: true,
            testTimeout: 15000,
            // Let `globals.css?raw` through so token tests read the shipped values.
            css: { include: [/globals\.css/] },
          },
        },
        {
          extends: true,
          plugins: [storybookTest({ configDir: resolve(import.meta.dirname, ".storybook") })],
          test: {
            name: "storybook",
            browser: {
              enabled: true,
              headless: true,
              provider: playwright({}),
              instances: [{ browser: "chromium" }],
            },
          },
        },
      ],
      coverage: {
        provider: "v8",
        include: ["src/**/*.{ts,tsx}"],
        exclude: [
          "src/lib/api/schema.d.ts",
          "src/components/ui/**",
          "src/**/*.stories.tsx",
          "src/**/*.test.{ts,tsx}",
          "src/test/**",
          // Entry point: only mounts <App/>; exercised by every Playwright spec.
          "src/main.tsx",
        ],
        reporter: ["text-summary", "lcov"],
        thresholds: { lines: COVERAGE_LINES },
      },
    },
  }),
);
