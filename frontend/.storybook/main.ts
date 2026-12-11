/**
 * Storybook: the living style guide (BLU-006 §13.2). React + Vite builder, a11y and Vitest
 * add-ons. Stories sit next to components (`*.stories.tsx`).
 */
import type { StorybookConfig } from "@storybook/react-vite";

const config: StorybookConfig = {
  stories: ["../src/**/*.stories.@(ts|tsx)"],
  addons: ["@storybook/addon-a11y", "@storybook/addon-vitest"],
  framework: { name: "@storybook/react-vite", options: {} },
  core: { disableTelemetry: true },
};

export default config;
