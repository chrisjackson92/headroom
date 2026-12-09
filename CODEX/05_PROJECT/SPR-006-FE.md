---
id: SPR-006-FE
title: "Budget — Month View, Safe-to-Spend, Starter Wizard"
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

> **BLUF:** Sprint SPR-006-FE delivers the budget month page (summary, Safe-to-Spend, lens, lines by group, editing, rollover modes), month navigation with copy-previous and income override, and the five-step starter wizard with style presets. 3 tasks (T-079…T-081) for the Frontend Developer (AGT-002-FE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-006-FE: Budget — Month View, Safe-to-Spend, Starter Wizard

**Phase:** 6 — Budget Engine
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Frontend Developer (AGT-002-FE)
**Dependencies:** SPR-005-FE CLOSED; SPR-006-BE contract-stub PR (T-074) merged
**Contracts:** CON-002 §8
**Sprint branch:** `feature/SPR-006-FE-budget`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | TSDoc on exported components/hooks/utilities with `@example` → story |
| **GOV-002** | AGT-002-FE §7 test matrix; stories for every domain/chart component; Playwright + axe for each new flow |
| **GOV-003** | v3.0.0 §8 (React/TS, WCAG 2.2 AA) + §13 (ESLint) + §15–§19; PR completes §20; BLU-006 §14 self-check. **Sprint focus:** Glossary terms and info tooltips for STS, rollover, sinking funds, and budget styles (BLU-006 §14 #10); no client-side budget math |
| **GOV-004** | Route error boundaries; all API errors via `problem.ts`; GOV.UK error summary + inline errors on forms |
| **GOV-005** | Branch `feature/SPR-006-FE-budget`. Commits `feat(SPR-006-FE): T-XXX …`. One PR per sprint (EVO-002 item 3) |
| **GOV-006** | No `console.*` in `src/` |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; missing API fields → `EVO-`, never cast around types |
| **GOV-008** | Same origin via Vite proxy; no CORS; `DO_NOT_TRACK=1`; Impeccable rules per BLU-006 §13.1 |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Frontend Developer Tasks

### T-079: Budget month page
- **Backlog:** F-035
- **Branch:** `feature/SPR-006-FE-budget`
- **Dependencies:** T-074 merged
- **Contracts:** CON-002 §8
- **Blueprints:** BLU-004 §7.3; BLU-005 §2–§4
- **Deliverable:**
  - Summary, STS figure, 50/30/20 lens, lines grouped (MeterList), inline plan edit, rollover mode select, closed-month notice (EVO-002 item 4 copy)
- **Acceptance criteria:**
  - `month_closed` handled with explanation
  - Every figure rendered from the DTO
- **Status:** [ ] Not Started

### T-080: Month navigation and actions
- **Backlog:** F-036
- **Branch:** `feature/SPR-006-FE-budget`
- **Dependencies:** T-079
- **Contracts:** CON-002 §8
- **Blueprints:** —
- **Deliverable:**
  - Month in URL, previous/next, copy previous month, income override dialog
- **Acceptance criteria:**
  - Back/forward navigation restores month
- **Status:** [ ] Not Started

### T-081: Starter wizard
- **Backlog:** F-037
- **Branch:** `feature/SPR-006-FE-budget`
- **Dependencies:** T-074 merged
- **Contracts:** CON-002 §8 wizard
- **Blueprints:** BLU-005 §4.1, §5
- **Deliverable:**
  - `/budget/setup` 5 steps: income, fixed, style (presets Relaxed…Aggressive, Balanced default, Custom with sum-to-100), suggested style, review/apply; back links each step
- **Acceptance criteria:**
  - Custom % sum enforced with an accessible error
  - Playwright screenshot of step 5 (BLU-006 §13.3)
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-079 | FE | [ ] | `feature/SPR-006-FE-budget` | [ ] |
| T-080 | FE | [ ] | `feature/SPR-006-FE-budget` | [ ] |
| T-081 | FE | [ ] | `feature/SPR-006-FE-budget` | [ ] |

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
