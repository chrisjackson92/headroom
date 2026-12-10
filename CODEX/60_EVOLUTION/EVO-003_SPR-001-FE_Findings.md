---
id: EVO-003
title: "SPR-001-FE Findings — Destructive Text Contrast, Allowlist Companions, shadcn Animation CSS"
type: proposal
status: DRAFT
owner: architect
agents: [coder, architect]
tags: [evolution, frontend, accessibility, dependencies]
related: [BLU-004, BLU-006, GOV-003, EVO-002, SPR-001-FE]
created: 2026-12-10
updated: 2026-12-10
version: 0.1.0
---

> **BLUF:** Raised by the Frontend Developer (AGT-002-FE) during SPR-001-FE. Three items need an Architect decision (and Human approval where a BLU changes). Nothing here was self-fixed in a CON-/BLU-/GOV- document. If another EVO-003 lands first, renumber this one.

# EVO-003: SPR-001-FE Findings

## Item 1 — `--destructive` fails 4.5:1 as text (BLU-004 §7.1)

**Finding (computed by `src/lib/viz/tokens.test.ts` from `globals.css`):**

| Use | Pair | Ratio | WCAG AA |
|:----|:-----|:------|:--------|
| Error text on light surface | `#dc3c3d` on `#ffffff` | 4.41:1 | Fails 1.4.3 (needs 4.5) |
| Error text on dark surface | `#dc3c3d` on `#191919` | 3.98:1 | Fails 1.4.3 |
| White label on destructive button | `#ffffff` on `#dc3c3d` | 4.41:1 | Fails 1.4.3 |
| Icon / border (non-text) | `#dc3c3d` on either surface | ≥ 3.98:1 | Passes 1.4.11 (3:1) |

BLU-004 §7.1 assigns `--destructive` to "Delete actions, errors", and BLU-006 §7 wants GOV.UK inline error text. SPR-002 forms will need error text.

**Current handling (no BLU change):** `--destructive` is used only as a non-text indicator (icons, borders). `ErrorState` writes its message in `--text-primary` next to a critical-status icon. The shadcn `destructive` button and `FormMessage` variants are not used yet.

**Proposal:** add selected text-safe values, e.g. `--destructive-text` (light ≈ `#b3261e`, dark ≈ `#ff8a80`; validate before adopting) and `--destructive-foreground` for filled buttons, then amend BLU-004 §7.1.

## Item 2 — Packages added that are not literally named in BLU-004 §11 / BLU-006 §15

Each is a required peer dependency or an official companion of an allowlisted tool (Architect's SPR-001-FE instructions). Request: ratify by listing them in BLU-004 §11.

| Package | Reason |
|:--------|:-------|
| `@tanstack/eslint-plugin-query` | Named in the GOV-003 §12.3 ESLint profile; official TanStack Query companion |
| `eslint-plugin-storybook` | Official Storybook companion (lint rules for stories) |
| `@testing-library/dom` | Required peer dependency of `@testing-library/react` 16 |
| `@types/react`, `@types/react-dom`, `@types/node` | Type packages for allowlisted packages / Node 24 |
| `playwright` | Required peer of `@vitest/browser-playwright` (Storybook Vitest add-on, browser mode) |
| `@vitest/browser`, `@vitest/browser-playwright` | Required peers of `@storybook/addon-vitest` |
| `radix-ui` | The single Radix package current shadcn/ui installs (allowlisted as "Radix packages pulled in by shadcn/ui") |
| `impeccable` optional deps `@impeccable/cli-*` | Platform binaries of the pinned Impeccable CLI (same publisher/repo) |

**Removed after shadcn installed them:** `next-themes` (Sonner wrapper rewired to our `ThemeProvider`) and `cn` (an unrelated npm package the CLI installed by misreading the `@/lib/cn` alias).

**Version notes (no action needed unless the Architect disagrees):** ESLint stays on 9.39.5 because `eslint-plugin-jsx-a11y` 6.10.2 does not support ESLint 10. Vite 7.3.8, React Router 7.18.7 and TypeScript 5.9.3 follow the CODEX majors even though newer majors exist.

## Item 3 — `tw-animate-css` not installed

`shadcn init` normally adds `tw-animate-css` (third party, not on the allowlist). Without it, the `animate-in`/`animate-out` classes on Dialog, Dropdown and Tooltip do nothing: the primitives open and close instantly. This is accessible and within BLU-006 §9, but less polished. **Decision needed:** allowlist it, or write the ≤ 200 ms enter/exit keyframes in `globals.css`.

## Item 4 — `/health/*` is outside the dev proxy (information)

CON-002 §14 health routes are not under `/api`, so the Vite dev proxy (CON-001 §1) does not forward them. Only `hooks/api/use-health.ts` (the reference hook) uses them, and production is same-origin. No change proposed unless the SPA ever needs health in dev.
