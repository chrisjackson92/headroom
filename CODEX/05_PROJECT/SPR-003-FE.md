---
id: SPR-003-FE
title: "Connections, Accounts & Net Worth — Plaid Link, Chart Kit"
type: how-to
status: ACTIVE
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

[Architect fills this in during audit.]

**Verdict:** PASS / FAIL
**Deploy approved:** YES / NO
