---
id: SPR-003-FE
title: "Connections, Accounts & Net Worth — Plaid Link, Chart Kit"
type: how-to
status: REVIEW
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, frontend]
related: [BCK-001, AGT-002-FE, BLU-004, BLU-006, CON-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-003-FE builds the chart kit that every later visualization uses, Plaid Link (link and update mode), the connections settings, sync status, the accounts page with net worth, the net worth history chart, and account deletion. 6 tasks (T-043…T-048) for the Frontend Developer (AGT-002-FE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-003-FE: Connections, Accounts & Net Worth — Plaid Link, Chart Kit

**Phase:** 3 — Connections, Accounts & Net Worth
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Frontend Developer (AGT-002-FE)
**Dependencies:** SPR-002-FE CLOSED; SPR-003-BE contract-stub PR (T-035) merged
**Contracts:** CON-002 §2 (`DELETE /me`), §3, §4
**Sprint branch:** `feature/SPR-003-FE-connections`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | TSDoc on exported components/hooks/utilities with `@example` → story |
| **GOV-002** | AGT-002-FE §7 test matrix; stories for every domain/chart component; Playwright + axe for each new flow |
| **GOV-003** | v3.0.0 §8 (React/TS, WCAG 2.2 AA) + §13 (ESLint) + §15–§19; PR completes §20; BLU-006 §14 self-check. **Sprint focus:** Plaid Link is the **only** third-party script (CSP verified by A-028); no tokens touch the frontend except the short-lived link token |
| **GOV-004** | Route error boundaries; all API errors via `problem.ts`; GOV.UK error summary + inline errors on forms |
| **GOV-005** | Branch `feature/SPR-003-FE-connections`. Commits `feat(SPR-003-FE): T-XXX …`. One PR per sprint (EVO-002 item 3) |
| **GOV-006** | No `console.*` in `src/` |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; missing API fields → `EVO-`, never cast around types |
| **GOV-008** | Same origin via Vite proxy; no CORS; `DO_NOT_TRACK=1`; Impeccable rules per BLU-006 §13.1 |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Frontend Developer Tasks

### T-043: Chart kit
- **Backlog:** F-009
- **Branch:** `feature/SPR-003-FE-connections`
- **Dependencies:** T-011 (SPR-001)
- **Contracts:** —
- **Blueprints:** BLU-004 §7.2–§7.4; dataviz method
- **Deliverable:**
  - `components/charts`: ChartFrame (title, legend, **View as table**), HeroFigure, StatTile, Meter, MeterList, RankedBars, StackedColumns, GroupedColumns, TrendLine, TrendArea, ChartTable, ChartLegend
  - Fixed slot palette from `viz/tokens.ts`; marks per §7.4; hover tooltips; keyboard point navigation with `aria-live`; reduced motion
- **Acceptance criteria:**
  - Stories for each component in light/dark, empty, and long-label cases; Storybook a11y clean
  - Color follows entity: hiding a series never repaints others (test)
  - No dual-axis API exists in the kit
- **Status:** [x] Done (branch `feature/SPR-003-FE-connections`)

### T-044: Settings › Connections + Plaid Link
- **Backlog:** F-018
- **Branch:** `feature/SPR-003-FE-connections`
- **Dependencies:** T-035 merged
- **Contracts:** CON-002 §3
- **Blueprints:** BLU-004 §4.3
- **Deliverable:**
  - Connections list (status, last synced, accounts); `PlaidLinkButton` (link + update mode; `Idempotency-Key` per Link session via `crypto.randomUUID()`)
  - Sync now (429 handled), disconnect dialog (keep history default; delete data option), `duplicate_connection` message
- **Acceptance criteria:**
  - Link `onExit` with error shows a recoverable message
  - Disconnect requires explicit confirmation
- **Status:** [x] Done (branch `feature/SPR-003-FE-connections`)

### T-045: Sync status
- **Backlog:** F-019
- **Branch:** `feature/SPR-003-FE-connections`
- **Dependencies:** T-044
- **Contracts:** CON-002 §3
- **Blueprints:** BLU-006 §14 #1, #9
- **Deliverable:**
  - TopBar indicator: last synced, syncing, needs reauth → 'Reconnect' launching update mode
- **Acceptance criteria:**
  - Status changes announced politely (`aria-live`)
- **Status:** [x] Done (branch `feature/SPR-003-FE-connections`)

### T-046: Accounts page
- **Backlog:** F-020
- **Branch:** `feature/SPR-003-FE-connections`
- **Dependencies:** T-043, T-044
- **Contracts:** CON-002 §4
- **Blueprints:** BLU-004 §6.1, §7.3
- **Deliverable:**
  - Accounts grouped by type with balances, net worth StatTile (value, delta, sparkline), rename/hide/include-in-net-worth/include-in-budget
- **Acceptance criteria:**
  - All totals come from `/net-worth` (no client sums)
  - Four data states covered
- **Status:** [x] Done (branch `feature/SPR-003-FE-connections`)

### T-047: Net worth history
- **Backlog:** F-021
- **Branch:** `feature/SPR-003-FE-connections`
- **Dependencies:** T-043
- **Contracts:** CON-002 §4
- **Blueprints:** BLU-004 §7.3
- **Deliverable:**
  - TrendArea with toggle to assets vs. liabilities lines; range filter in URL params
- **Acceptance criteria:**
  - Table view matches chart data
- **Status:** [x] Done (branch `feature/SPR-003-FE-connections`)

### T-048: Delete account
- **Backlog:** F-022
- **Branch:** `feature/SPR-003-FE-connections`
- **Dependencies:** T-035 merged
- **Contracts:** CON-002 §2 `DELETE /me`
- **Blueprints:** BLU-006 §14 #5
- **Deliverable:**
  - Settings › Security danger zone: explain consequences, password (+ MFA code), typed confirmation, then sign-out to landing
- **Acceptance criteria:**
  - Cannot submit without confirmation; demo user sees it disabled
- **Status:** [x] Done (branch `feature/SPR-003-FE-connections`)

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-043 | FE | [x] | `feature/SPR-003-FE-connections` | [ ] |
| T-044 | FE | [x] | `feature/SPR-003-FE-connections` | [ ] |
| T-045 | FE | [x] | `feature/SPR-003-FE-connections` | [ ] |
| T-046 | FE | [x] | `feature/SPR-003-FE-connections` | [ ] |
| T-047 | FE | [x] | `feature/SPR-003-FE-connections` | [ ] |
| T-048 | FE | [x] | `feature/SPR-003-FE-connections` | [ ] |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| 1 | EVO-002 approval (idempotency table, allowlist, PR rule, carry recalculation) | Architect | EVO-002 | Resolved 2026-12-09 |
| 2 | Meter ramp: the sequential ramp's dark end (`#0e3d7e`) fails 3:1 on the dark surface, so `Meter` fill and track use slot-1 tints instead. BLU-004 §7 does not say which to use; needs a ruling. | AGT-002-FE | none yet | Resolved by Architect 2026-12-12 (accepted; fold into the BLU-004 §7 clarification EVO) |
| 3 | CON-002 EVO-007 clarifications are still "proposed"; this sprint builds to the contract as merged. If the proposal changes a shape, regenerate `schema.d.ts` (`npm run check:api-drift` is green today). | AGT-002-FE | EVO-007 | Resolved: EVO-007 approved 2026-12-12; no shape changed |
| 4 | Top-bar "Reconnect" is a link to `/settings/connections?reconnect=<id>`, which opens Plaid update mode there, not an in-place launch, so the Plaid script loads only on the connections page (T-044 rule). BLU-006 §8 says "launching update mode"; confirm the extra page hop is acceptable. | AGT-002-FE | none yet | Resolved by Architect 2026-12-12 (accepted; keeps the Plaid script off other pages) |
| 5 | Demo user and linking: the UI offers sandbox linking to everyone and leaves any demo restriction to the server (CON-002 §3 has no `notDemo` on link-token). If demo linking should be blocked, CON-002 needs to say so. | AGT-002-FE | none yet | Open (Architect): server decides; check demo behavior in A-033 |
| 6 | Deleting an account adds the session notice `account-deleted` (auth-context, login notices, `RequireAuth` redirect to `/`). BLU-004 §4.2 lists no such state; it is the smallest way to land on `/` instead of sign-in. | AGT-002-FE | none yet | Resolved by Architect 2026-12-12 (accepted as additive; fold into the BLU-004 §4.2 clarification EVO) |
| 7 | Unit tests were flaky under a full parallel run (lazy route chunks exceeding the 1 s default). Fixed in test setup only: `asyncUtilTimeout` 4 s and `testTimeout` 15 s. No test was skipped or loosened. | AGT-002-FE | none | Resolved |
| 8 | Not verified by this agent: real Plaid Link in a browser (A-028), the live API behind `/accounts` and `/connections` (501 until SPR-003-BE merges), Lighthouse budgets, and Impeccable `audit` / `critique` scores (the skill was not available in this session; `design:detect` is clean). | AGT-002-FE | A-028 | Open |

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

**Audit date:** 2026-12-12   **PR:** #26
**Sections:** P ✅  C ✅  Q ✅  T ✅  U ✅  A ✅

**Evidence reviewed**
- **CI:** all six checks green (`frontend`, `auth`, `build-test`, `docker-image`, `impeccable`, `conventional-title`).
- **A-0 pair check:** `schema.d.ts` regenerated from backend PR #25's real `openapi.json`: only the webhook path differs (a header description); `tsc --noEmit` passes.
- **Tests:** 582 unit tests (98% line coverage), 161 Storybook tests, 159 Playwright specs (390/1280, light/dark, axe zero violations); Impeccable URL scan on four rendered pages, zero findings.
- **Packages:** `recharts` 3.11.3 and `react-plaid-link` 5.0.0, both on the BLU-004 §11 allowlist, exact-pinned and lazy-loaded; initial bundle 189 kB gzip (limit 250 kB).
- **CI failure fixed properly:** a mobile overflow bug (long institution name in the sync indicator pushed the page 417 px wider than the screen); the fix has a regression test and no assertions were weakened.
- **Flaky tests:** root cause is first-load of lazy route chunks over the 1 s default; mitigated with a 4 s async and 15 s test timeout. Watch for slow tests (follow-up SPR-008).

**Security review notes:** Plaid script loads only on the connections page and only once a link token exists; link and public tokens stay in memory; one idempotency key per Link session; real linking shown only when `realLinkingEnabled && mfaEnabled`; account deletion needs the password, MFA code if on, and the typed word DELETE.

**Findings (none blocking)**
- Rulings on Blockers 2, 4 and 6 recorded above; BLU-004 clarification EVO to follow.
- **Unverified:** real Plaid Link and the CSP origins in a browser (A-028); the live API (A-033); Lighthouse; Impeccable `audit`/`critique` scores (skill unavailable).

**SECURITY-CRITICAL files reviewed by Human:** pending (8 files, listed in the PR)
**Verdict:** PASS (merge after PR #25 and Human review)
**Deploy approved:** N/A
