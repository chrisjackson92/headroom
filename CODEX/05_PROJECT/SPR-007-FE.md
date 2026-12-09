---
id: SPR-007-FE
title: "Demo, Dashboard & Reports"
type: how-to
status: PLANNING
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, frontend]
related: [BCK-001, AGT-002-FE, BLU-004, BLU-006, CON-002, BLU-002-SD]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-007-FE delivers one-click demo with the demo banner, the dashboard, the five report tabs with table views, and the visual-regression and Lighthouse gates on the deterministic demo seed. 4 tasks (T-086…T-089) for the Frontend Developer (AGT-002-FE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-007-FE: Demo, Dashboard & Reports

**Phase:** 7 — Demo, Reports & Dashboard
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Frontend Developer (AGT-002-FE)
**Dependencies:** SPR-006-FE CLOSED; SPR-007-BE contract-stub PR (T-082) merged
**Contracts:** CON-002 §1 (`demo`), §10, §11
**Sprint branch:** `feature/SPR-007-FE-demo-reports`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | TSDoc on exported components/hooks/utilities with `@example` → story |
| **GOV-002** | AGT-002-FE §7 test matrix; stories for every domain/chart component; Playwright + axe for each new flow. **Sprint focus:** Playwright screenshot baselines (light/dark × 390/1280) on the demo seed with frozen clock; Lighthouse CI budgets as errors |
| **GOV-003** | v3.0.0 §8 (React/TS, WCAG 2.2 AA) + §13 (ESLint) + §15–§19; PR completes §20; BLU-006 §14 self-check |
| **GOV-004** | Route error boundaries; all API errors via `problem.ts`; GOV.UK error summary + inline errors on forms |
| **GOV-005** | Branch `feature/SPR-007-FE-demo-reports`. Commits `feat(SPR-007-FE): T-XXX …`. One PR per sprint (EVO-002 item 3) |
| **GOV-006** | No `console.*` in `src/` |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; missing API fields → `EVO-`, never cast around types |
| **GOV-008** | Same origin via Vite proxy; no CORS; `DO_NOT_TRACK=1`; Impeccable rules per BLU-006 §13.1 |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Frontend Developer Tasks

### T-086: Demo entry and banner
- **Backlog:** F-038
- **Branch:** `feature/SPR-007-FE-demo-reports`
- **Dependencies:** T-082 merged
- **Contracts:** CON-002 §1 `demo`
- **Blueprints:** BLU-004 §6.2
- **Deliverable:**
  - 'Try the demo' on landing; `DemoBanner` in AppShell; `demo_restricted` → friendly explanation
- **Acceptance criteria:**
  - Demo rate-limit (429) handled
- **Status:** [ ] Not Started

### T-087: Dashboard
- **Backlog:** F-039
- **Branch:** `feature/SPR-007-FE-demo-reports`
- **Dependencies:** T-082 merged; T-043
- **Contracts:** CON-002 §11
- **Blueprints:** BLU-004 §7.3
- **Deliverable:**
  - STS HeroFigure + meter, net worth StatTile, budget status MeterList, upcoming, goals, alerts — one query
- **Acceptance criteria:**
  - ≤ 1 hero figure; status icons + labels
- **Status:** [ ] Not Started

### T-088: Reports
- **Backlog:** F-040
- **Branch:** `feature/SPR-007-FE-demo-reports`
- **Dependencies:** T-082 merged; T-043
- **Contracts:** CON-002 §10
- **Blueprints:** BLU-004 §7.3
- **Deliverable:**
  - `/reports?tab=` spending (RankedBars + budget ticks), trends (StackedColumns), yoy (GroupedColumns emphasis), income (GroupedColumns + net line, single axis), lens (100% stacked + targets); filters in one row
- **Acceptance criteria:**
  - Every tab has View as table
  - Chart forms match BLU-004 §7.3 exactly (A-047)
- **Status:** [ ] Not Started

### T-089: Visual and performance gates
- **Backlog:** F-041
- **Branch:** `feature/SPR-007-FE-demo-reports`
- **Dependencies:** T-086…T-088
- **Contracts:** —
- **Blueprints:** BLU-006 §12, §13.3, §13.4
- **Deliverable:**
  - Screenshot tests for Dashboard, Budget, Transactions, Reports tabs, Wizard step 5, Settings › Security; Lighthouse CI on `/dashboard`, `/budget`, `/transactions`, `/reports?tab=trends`
- **Acceptance criteria:**
  - `maxDiffPixelRatio: 0.01`; baselines committed
  - §12 budgets enforced as errors in CI
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-086 | FE | [ ] | `feature/SPR-007-FE-demo-reports` | [ ] |
| T-087 | FE | [ ] | `feature/SPR-007-FE-demo-reports` | [ ] |
| T-088 | FE | [ ] | `feature/SPR-007-FE-demo-reports` | [ ] |
| T-089 | FE | [ ] | `feature/SPR-007-FE-demo-reports` | [ ] |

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
