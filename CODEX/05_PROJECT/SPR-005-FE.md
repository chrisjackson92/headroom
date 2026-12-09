---
id: SPR-005-FE
title: "Recurring, Goals, Sinking Funds & Limits"
type: how-to
status: PLANNING
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, frontend]
related: [BCK-001, AGT-002-FE, BLU-004, BLU-005, BLU-006, CON-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-005-FE delivers the recurring page (suggested, confirmed, next 30 days), goals with contributions and projections, sinking funds, and spending limits as meter lists. 4 tasks (T-070…T-073) for the Frontend Developer (AGT-002-FE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-005-FE: Recurring, Goals, Sinking Funds & Limits

**Phase:** 5 — Recurring, Goals & Limits
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Frontend Developer (AGT-002-FE)
**Dependencies:** SPR-004-FE CLOSED; SPR-005-BE contract-stub PR (T-064) merged
**Contracts:** CON-002 §7, §9
**Sprint branch:** `feature/SPR-005-FE-recurring-goals`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | TSDoc on exported components/hooks/utilities with `@example` → story |
| **GOV-002** | AGT-002-FE §7 test matrix; stories for every domain/chart component; Playwright + axe for each new flow |
| **GOV-003** | v3.0.0 §8 (React/TS, WCAG 2.2 AA) + §13 (ESLint) + §15–§19; PR completes §20; BLU-006 §14 self-check. **Sprint focus:** Status colors only with icon + label (BLU-004 §7.2); progress values only from the API |
| **GOV-004** | Route error boundaries; all API errors via `problem.ts`; GOV.UK error summary + inline errors on forms |
| **GOV-005** | Branch `feature/SPR-005-FE-recurring-goals`. Commits `feat(SPR-005-FE): T-XXX …`. One PR per sprint (EVO-002 item 3) |
| **GOV-006** | No `console.*` in `src/` |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; missing API fields → `EVO-`, never cast around types |
| **GOV-008** | Same origin via Vite proxy; no CORS; `DO_NOT_TRACK=1`; Impeccable rules per BLU-006 §13.1 |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Frontend Developer Tasks

### T-070: Recurring page
- **Backlog:** F-031
- **Branch:** `feature/SPR-005-FE-recurring-goals`
- **Dependencies:** T-064 merged
- **Contracts:** CON-002 §7
- **Blueprints:** BLU-004 §6.1
- **Deliverable:**
  - Suggested (confirm / dismiss), confirmed bills and income, edit; next 30 days timeline
- **Acceptance criteria:**
  - Confirm/dismiss acknowledged with Undo
- **Status:** [ ] Not Started

### T-071: Goals
- **Backlog:** F-032
- **Branch:** `feature/SPR-005-FE-recurring-goals`
- **Dependencies:** T-064 merged
- **Contracts:** CON-002 §9
- **Blueprints:** BLU-004 §7.3; BLU-005 §1.3
- **Deliverable:**
  - Goals list (MeterList), goal detail with contributions table, add/delete contribution, projected date
- **Acceptance criteria:**
  - Four data states; table view on meters
- **Status:** [ ] Not Started

### T-072: Sinking funds
- **Backlog:** F-033
- **Branch:** `feature/SPR-005-FE-recurring-goals`
- **Dependencies:** T-064 merged
- **Contracts:** CON-002 §9
- **Blueprints:** BLU-005 §1.1
- **Deliverable:**
  - Sinking funds list and editor; explains the auto-created category
- **Acceptance criteria:**
  - Delete offers archive-category option
- **Status:** [ ] Not Started

### T-073: Spending limits
- **Backlog:** F-034
- **Branch:** `feature/SPR-005-FE-recurring-goals`
- **Dependencies:** T-064 merged
- **Contracts:** CON-002 §9
- **Blueprints:** BLU-004 §7.2, §7.3
- **Deliverable:**
  - Limits MeterList with warning (≥ 80%) and over-limit status icon + label
- **Acceptance criteria:**
  - Status never conveyed by color alone (test)
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-070 | FE | [ ] | `feature/SPR-005-FE-recurring-goals` | [ ] |
| T-071 | FE | [ ] | `feature/SPR-005-FE-recurring-goals` | [ ] |
| T-072 | FE | [ ] | `feature/SPR-005-FE-recurring-goals` | [ ] |
| T-073 | FE | [ ] | `feature/SPR-005-FE-recurring-goals` | [ ] |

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
