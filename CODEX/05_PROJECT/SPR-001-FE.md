---
id: SPR-001-FE
title: "Foundation — App Shell, Tokens, API Pipeline, Tooling"
type: how-to
status: CLOSED
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, frontend]
related: [BCK-001, AGT-002-FE, BLU-004, BLU-006, CON-001, CON-002, GOV-008]
created: 2026-12-09
updated: 2026-12-10
version: 1.0.0
---

> **BLUF:** Sprint SPR-001-FE stands up the SPA: strict TypeScript scaffold, tokens and theming, the generated-types API pipeline with CSRF/401 middleware, the full route skeleton and app shell, shared money/date libraries, test harness, Storybook, Impeccable (with cautions), and CI. 8 tasks (T-010…T-017) for the Frontend Developer (AGT-002-FE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-001-FE: Foundation — App Shell, Tokens, API Pipeline, Tooling

**Phase:** 1 — Foundation
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Frontend Developer (AGT-002-FE)
**Dependencies:** None (runs in parallel with SPR-001-BE). Needs A-010/A-011
**Contracts:** CON-001 §1, §2.2, §3, §8 · BLU-004 §1–§7 · BLU-006
**Sprint branch:** `feature/SPR-001-FE-foundation`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | TSDoc on exported components/hooks/utilities with `@example` → story |
| **GOV-002** | AGT-002-FE §7 test matrix; stories for every domain/chart component; Playwright + axe for each new flow |
| **GOV-003** | v3.0.0 §8 (React/TS, WCAG 2.2 AA) + §13 (ESLint) + §15–§19; PR completes §20; BLU-006 §14 self-check. **Sprint focus:** ESLint flat config + TS strict baseline (GOV-003 §8, §13) established here; WCAG 2.2 AA from the first page |
| **GOV-004** | Route error boundaries; all API errors via `problem.ts`; GOV.UK error summary + inline errors on forms |
| **GOV-005** | Branch `feature/SPR-001-FE-foundation`. Commits `feat(SPR-001-FE): T-XXX …`. One PR per sprint (EVO-002 item 3) |
| **GOV-006** | No `console.*` in `src/` |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; missing API fields → `EVO-`, never cast around types |
| **GOV-008** | Same origin via Vite proxy; no CORS; `DO_NOT_TRACK=1`; Impeccable rules per BLU-006 §13.1. **Sprint focus:** Same origin only: Vite proxy `/api` → `:5080`; no CORS; `DO_NOT_TRACK=1` in CI |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Frontend Developer Tasks

### T-010: Scaffold and lint baseline
- **Backlog:** F-001
- **Branch:** `feature/SPR-001-FE-foundation`
- **Dependencies:** None
- **Contracts:** —
- **Blueprints:** BLU-004 §1.1, §2; GOV-003 §8, §13
- **Deliverable:**
  - Vite 7 + React 19 + TS (`strict`, `noUncheckedIndexedAccess`, `exactOptionalPropertyTypes`); `@/` alias
  - ESLint flat config (typescript-eslint strict type-checked, react-hooks, jsx-a11y, `no-console`), Prettier
  - Scripts: `dev`, `build`, `preview`, `typecheck`, `lint`, `test`, `test:e2e`, `gen:api`, `design:sync`, `storybook`, `build-storybook`, `test-storybook`
  - Vite proxy `/api` → `http://localhost:5080`; `.nvmrc` (24); exact pins + lockfile
- **Acceptance criteria:**
  - `npm ci && npm run typecheck && npm run lint && npm run build` pass
  - Only BLU-004 §11 / BLU-006 §15 allowlisted packages (EVO-002 item 2)
- **Status:** [x] Done

### T-011: Tokens, theme, shadcn primitives
- **Backlog:** F-002
- **Branch:** `feature/SPR-001-FE-foundation`
- **Dependencies:** T-010
- **Contracts:** —
- **Blueprints:** BLU-004 §7.1, §7.5; BLU-006
- **Deliverable:**
  - Tailwind v4 (`@tailwindcss/vite`); `styles/globals.css` with BLU-004 §7.1 tokens (light + dark selected values), §7.5 type scale, tabular numerals
  - shadcn init + primitives: button, input, label, form, card, dialog, dropdown-menu, table, tabs, tooltip, skeleton, sonner, badge, alert
  - `ThemeProvider` (OS default + `data-theme` override); `lib/viz/tokens.ts` mirrors the chart palette
- **Acceptance criteria:**
  - Text tokens ≥ 4.5:1 on their surfaces in both themes (unit test computes contrast)
  - CI check: no hex color literals outside `globals.css` and `lib/viz/tokens.ts`
- **Status:** [x] Done

### T-012: API client pipeline
- **Backlog:** F-003
- **Branch:** `feature/SPR-001-FE-foundation`
- **Dependencies:** T-010; T-007 (BE `openapi.json`)
- **Contracts:** CON-001 §2.2, §3, §8
- **Blueprints:** BLU-004 §3
- **Deliverable:**
  - `gen:api` → `src/lib/api/schema.d.ts` from `backend/openapi.json`
  - `client.ts` (openapi-fetch, `credentials: "same-origin"`, CSRF middleware, 401 → `hr:unauthenticated`)
  - `problem.ts` → `ApiError { status, code, fieldErrors }`; `query-keys.ts`; QueryClient defaults (no retry on 4xx)
- **Acceptance criteria:**
  - `X-XSRF-TOKEN` sent on unsafe methods only (test)
  - 401 on `/login` does not dispatch the event (test)
  - Problem parsing covers 401, 403, 404, 409, 422 (field errors), 429, 500, and non-JSON bodies
- **Status:** [x] Done

### T-013: Router, layouts, app shell
- **Backlog:** F-004
- **Branch:** `feature/SPR-001-FE-foundation`
- **Dependencies:** T-011
- **Contracts:** —
- **Blueprints:** BLU-004 §1.2, §6
- **Deliverable:**
  - Every BLU-004 §6.1 route as a lazy placeholder page with an `<h1>`; NotFound; per-route error boundary
  - `PublicLayout`; `AppShell` (Sidebar, TopBar, mobile bottom tab bar < 768 px); skip link; focus moves to `<h1>` on navigation
  - `RequireAuth` / `RequireAdmin` placeholders (real in SPR-002)
- **Acceptance criteria:**
  - Playwright: each route renders its `<h1>`; axe zero violations in light and dark at 390 and 1280 px
  - Keyboard-only: skip link reaches main content; tab order follows visual order
- **Status:** [x] Done

### T-014: Money, dates, data states
- **Backlog:** F-005
- **Branch:** `feature/SPR-001-FE-foundation`
- **Dependencies:** T-011
- **Contracts:** CON-001 §8
- **Blueprints:** BLU-004 §1.1, §5.1; BLU-006 money display
- **Deliverable:**
  - `lib/money.ts` (`formatMoney`, sign rules per BLU-006), `lib/dates.ts` (local calendar parsing for `Date`/`Month`)
  - `MoneyText` (tabular, accessible sign), `DataBoundary` (loading skeleton / empty / error + retry / content), `PageHeader`
- **Acceptance criteria:**
  - Date tests pass with `TZ=America/Los_Angeles` and `TZ=Pacific/Auckland`
  - No arithmetic on money values anywhere in `src/` (lint rule or review check)
  - Stories for every state
- **Status:** [x] Done

### T-015: Test harness
- **Backlog:** F-006
- **Branch:** `feature/SPR-001-FE-foundation`
- **Dependencies:** T-012
- **Contracts:** —
- **Blueprints:** BLU-004 testing; GOV-002
- **Deliverable:**
  - Vitest (jsdom) + Testing Library setup; MSW server with handlers typed from `schema.d.ts`; render helpers with providers
  - Playwright config (chromium desktop + mobile viewport), axe helper, `page.clock` helper
- **Acceptance criteria:**
  - Example unit, hook, page, and E2E tests pass in CI
- **Status:** [x] Done

### T-016: Storybook and Impeccable
- **Backlog:** F-007
- **Branch:** `feature/SPR-001-FE-foundation`
- **Dependencies:** T-011
- **Contracts:** —
- **Blueprints:** BLU-006 §13.1, §13.2
- **Deliverable:**
  - Storybook (react-vite) + `addon-a11y` + `addon-vitest`; a11y violations fail `test-storybook`
  - Impeccable pinned devDependency; telemetry off; config with CODEX-precedence disabled rules (`REASON:` + `REF:`)
  - `design:sync` generates `PRODUCT.md` / `DESIGN.md` from BLU-006 + BLU-004 §7 with the GENERATED header
  - Detector in CI with SARIF upload (report-only this sprint). **Hook stays disabled** until A-015 approval
- **Acceptance criteria:**
  - Adding an `impeccable live` or `impeccable:*` script fails lint (fixture test)
  - `design:sync` is idempotent (second run → no diff)
- **Status:** [x] Done

### T-017: Frontend CI
- **Backlog:** F-008
- **Branch:** `feature/SPR-001-FE-foundation`
- **Dependencies:** T-010…T-016
- **Contracts:** —
- **Blueprints:** GOV-008 §6; BLU-006 §13
- **Deliverable:**
  - `.github/workflows/frontend.yml`: `npm ci`, typecheck, lint, unit tests + coverage, build, `gen:api` drift, Storybook build + test, Playwright (chromium) + axe, Impeccable SARIF; `DO_NOT_TRACK=1`
- **Acceptance criteria:**
  - CI green on the sprint PR
  - A stale `schema.d.ts` fails CI
- **Status:** [x] Done

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-010 | FE | [x] | `feature/SPR-001-FE-foundation` | [ ] |
| T-011 | FE | [x] | `feature/SPR-001-FE-foundation` | [ ] |
| T-012 | FE | [x] | `feature/SPR-001-FE-foundation` | [ ] |
| T-013 | FE | [x] | `feature/SPR-001-FE-foundation` | [ ] |
| T-014 | FE | [x] | `feature/SPR-001-FE-foundation` | [ ] |
| T-015 | FE | [x] | `feature/SPR-001-FE-foundation` | [ ] |
| T-016 | FE | [x] | `feature/SPR-001-FE-foundation` | [ ] |
| T-017 | FE | [x] | `feature/SPR-001-FE-foundation` | [ ] |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| 1 | EVO-002 approval (idempotency table, allowlist, PR rule, carry recalculation) | Architect | EVO-002 | Resolved 2026-12-09 |
| 2 | `--destructive` (#dc3c3d) is below 4.5:1 as text in both themes (4.41 / 3.98). Used only as a non-text indicator until a text-safe token is approved | FE | EVO-003 item 1 | Open (Architect) |
| 3 | Packages added as required peers / official companions, not literally named in BLU-004 §11 / BLU-006 §15; need ratification | FE | EVO-003 item 2 | Open (Architect) |
| 4 | `tw-animate-css` (installed by `shadcn init`) not allowlisted, so not installed: shadcn enter/exit animations are no-ops | FE | EVO-003 item 3 | Open (Architect) |
| 5 | Impeccable design hook stays disabled until A-015 approves the hook script at 4.13.2 | FE | A-015 | Open (Architect) |
| 6 | `/impeccable audit` and `/impeccable critique` are agent skills; installing them into the agent harness was out of scope for this run. Detector scans (source and built pages) are in the PR instead | FE | — | Open (Architect to decide) |

---

## Sprint Completion Criteria

- [ ] All tasks pass acceptance criteria
- [ ] All GOV compliance checks pass (Architect audit)
- [ ] All checks pass: `npm run typecheck && npm run lint && npm run test && npm run test:e2e && npm run test-storybook`
- [ ] CI green on the sprint PR
- [ ] Impeccable `audit` + `critique` scores pasted in the PR; BLU-006 §14 self-check done
- [ ] Architect audit complete (VER-001 checklist)
- [ ] No open `DEF-` reports against this sprint

---

## Audit Notes (Architect)

**Audit date:** 2026-12-10   **PR:** #1   **Commit:** 68c863e
**Sections:** P ✅  C ✅  Q ✅  T ✅  E/L/I ✅  U ✅  A ⏳ (A-019 integration waits for SPR-001-BE)

**Evidence reviewed**
- CI green: `frontend`, `conventional-title`, `impeccable`.
- 223 unit tests at 99.7% line coverage; 115 Playwright/axe tests; 31 Storybook stories with a11y.
- TZ matrix tests; API drift check; banned-script and hex checks, each with fixture tests.

**Code reviewed**
- **Process:** no CON-/BLU-/GOV- edits.
- **`client.ts` (SECURITY-CRITICAL):**
  - The CSRF header goes on unsafe methods only. It reads the cookie each request, and a missing cookie gives an empty header, so the server rejects the request rather than it silently succeeding.
  - The 401 event is suppressed on `/login*` only.
- **CI and dependencies:**
  - Actions are pinned to full SHAs, permissions are least-privilege, `npm audit --audit-level=high` runs, and installs are locked with `save-exact`.
- **Impeccable:** `impeccable@4.13.2` is the genuine package (repo `pbakaus/impeccable`, homepage impeccable.style). It has no install scripts. The engine binary is SHA-256-verified against a shipped checksum list. Its one disabled rule (`ai-color-palette`) carries `REASON` and `REF`.

**Findings**
- **Advisory, carried to SPR-002-FE T-027:** `unauthenticatedMiddleware` fires on **every** non-`/login` path, including public pages (`/`, `/register`, `/privacy`, …). An anonymous visitor's bootstrap `GET /api/auth/me` → 401 will raise `hr:unauthenticated`. The AuthProvider must treat a bootstrap 401 as "anonymous", not "session ended", and must redirect only from `RequireAuth` routes. An acceptance criterion has been added to T-027.
- **Not a defect:** `--destructive` text contrast is handled correctly for now (non-text use only). Resolution goes in EVO-003 item 1.
- **Not a defect:** extra packages are all peers or official companions. Ratification goes in EVO-003 item 2.

**Blocker dispositions**
- #2–#4 → EVO-003 (Architect recommendations recorded there; Human decision pending).
- #5 → A-015 done: the npm package contains no hook. The hook only arrives with `impeccable install`. It stays off.
- #6 → for SPR-001, detector scans are accepted in place of `audit`/`critique`. From SPR-002-FE, Impeccable skills are installed with `npx impeccable install --no-hooks` after Architect review (A-015 follow-up).

**SECURITY-CRITICAL files reviewed by Human:** pending (`frontend/src/lib/api/client.ts`)
**Verdict:** PASS (merge after Human review of `client.ts` and branch update)
**Deploy approved:** N/A (no deploy target until A-022)
