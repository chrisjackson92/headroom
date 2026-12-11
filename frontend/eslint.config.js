/**
 * ESLint flat config: the GOV-003 §13 (§12.3) TypeScript profile plus Headroom rules.
 *
 * Design decisions:
 * - `no-console` allows nothing in `src/` (GOV-006: no console.* in the SPA). This is stricter
 *   than the §12.3 sample, which allows warn/error.
 * - TODOs use the local `headroom/todo-format` rule (§18.3) instead of `no-warning-comments`
 *   for "todo"; FIXME/HACK remain banned outright.
 * - Generated and vendored code is ignored (GOV-003 §18.4): `schema.d.ts`, `components/ui/`.
 * - Plain JS tooling files (this config, local rules, scripts) are linted without type info.
 */
import js from "@eslint/js";
import pluginQuery from "@tanstack/eslint-plugin-query";
import jsxA11y from "eslint-plugin-jsx-a11y";
import reactHooks from "eslint-plugin-react-hooks";
import storybook from "eslint-plugin-storybook";
import globals from "globals";
import tseslint from "typescript-eslint";

import headroom from "./eslint-rules/index.js";

export default tseslint.config(
  {
    ignores: [
      "dist",
      "coverage",
      "storybook-static",
      "playwright-report",
      "test-results",
      "src/lib/api/schema.d.ts",
      "src/components/ui/**",
      "!.storybook",
    ],
  },
  js.configs.recommended,
  ...tseslint.configs.strictTypeChecked,
  ...tseslint.configs.stylisticTypeChecked,
  reactHooks.configs.flat["recommended-latest"],
  jsxA11y.flatConfigs.strict,
  ...pluginQuery.configs["flat/recommended"],
  ...storybook.configs["flat/recommended"],
  {
    plugins: { headroom },
    languageOptions: {
      parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname },
      globals: { ...globals.browser },
    },
    rules: {
      "@typescript-eslint/no-explicit-any": "error",
      "@typescript-eslint/no-non-null-assertion": "error",
      "@typescript-eslint/ban-ts-comment": [
        "error",
        { "ts-ignore": true, "ts-expect-error": "allow-with-description" },
      ],
      "no-console": "error",
      "no-eval": "error",
      "no-implied-eval": "off",
      "@typescript-eslint/no-implied-eval": "error",
      "no-new-func": "error",
      "no-labels": "error",
      "no-var": "error",
      complexity: ["error", 10],
      "max-depth": ["error", 4],
      "max-lines": ["error", { max: 500, skipBlankLines: true, skipComments: true }],
      "no-restricted-syntax": [
        "error",
        {
          selector: "JSXAttribute[name.name='dangerouslySetInnerHTML']",
          message: "Forbidden (GOV-003 §15).",
        },
        {
          selector: "MemberExpression[property.name='innerHTML']",
          message: "Forbidden (GOV-003 §15).",
        },
        {
          selector:
            "NewExpression[callee.name='Date'][arguments.length=1][arguments.0.type='Literal']",
          message: "Use lib/dates.ts (GOV-003 §16).",
        },
        {
          selector:
            "NewExpression[callee.name='Date'][arguments.length=1][arguments.0.type='TemplateLiteral']",
          message: "Use lib/dates.ts (GOV-003 §16).",
        },
      ],
      "no-warning-comments": ["error", { terms: ["fixme", "hack"], location: "start" }],
      "headroom/todo-format": "error",
      "headroom/suppression-reason": "error",
      "headroom/no-money-arithmetic": "error",
    },
  },
  {
    files: ["src/hooks/**/*.{ts,tsx}", "src/lib/**/*.{ts,tsx}"],
    rules: { "max-lines-per-function": ["error", 60] },
  },
  {
    files: ["src/**/*.tsx"],
    rules: { "max-lines-per-function": ["error", 150] },
  },
  {
    // Chart scaling is the one permitted use of arithmetic on money (GOV-003 §16).
    files: ["src/components/charts/**"],
    rules: { "headroom/no-money-arithmetic": "off" },
  },
  {
    // Test files: Testing Library `describe` blocks legitimately exceed component limits.
    files: ["**/*.test.{ts,tsx}", "**/*.stories.tsx", "e2e/**"],
    rules: { "max-lines-per-function": "off" },
  },
  {
    // Node tooling: config files, build scripts, Playwright specs.
    files: ["*.config.{js,ts}", "scripts/**", "eslint-rules/**", "e2e/**"],
    languageOptions: { globals: { ...globals.node } },
    rules: { "no-console": "off" },
  },
  {
    files: ["**/*.{js,mjs}"],
    ...tseslint.configs.disableTypeChecked,
  },
);
