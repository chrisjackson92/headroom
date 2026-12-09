---
id: SPR-004-FE
title: "Transactions & Categorization"
type: how-to
status: PLANNING
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, frontend]
related: [BCK-001, AGT-002-FE, BLU-004, BLU-006, CON-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-004-FE delivers the transactions experience: category picker, virtualized filterable list, edit with undo and rule creation, bulk categorize, account register, categories and rules settings, and CSV export. 8 tasks (T-056…T-063) for the Frontend Developer (AGT-002-FE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-004-FE: Transactions & Categorization

**Phase:** 4 — Transactions & Categorization
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Frontend Developer (AGT-002-FE)
**Dependencies:** SPR-003-FE CLOSED; SPR-004-BE contract-stub PR (T-049) merged
**Contracts:** CON-002 §5, §6
**Sprint branch:** `feature/SPR-004-FE-transactions`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | TSDoc on exported components/hooks/utilities with `@example` → story |
| **GOV-002** | AGT-002-FE §7 test matrix; stories for every domain/chart component; Playwright + axe for each new flow |
| **GOV-003** | v3.0.0 §8 (React/TS, WCAG 2.2 AA) + §13 (ESLint) + §15–§19; PR completes §20; BLU-006 §14 self-check. **Sprint focus:** Keyboard efficiency (BLU-006 §14 #7): list navigation, selection, and categorize all keyboard-operable |
| **GOV-004** | Route error boundaries; all API errors via `problem.ts`; GOV.UK error summary + inline errors on forms |
| **GOV-005** | Branch `feature/SPR-004-FE-transactions`. Commits `feat(SPR-004-FE): T-XXX …`. One PR per sprint (EVO-002 item 3) |
| **GOV-006** | No `console.*` in `src/` |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; missing API fields → `EVO-`, never cast around types |
| **GOV-008** | Same origin via Vite proxy; no CORS; `DO_NOT_TRACK=1`; Impeccable rules per BLU-006 §13.1 |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Frontend Developer Tasks

### T-056: CategoryPicker
- **Backlog:** F-026
- **Branch:** `feature/SPR-004-FE-transactions`
- **Dependencies:** T-049 merged
- **Contracts:** CON-002 §6
- **Blueprints:** BLU-006 §14 #6
- **Deliverable:**
  - Searchable 2-level picker; recent categories for this merchant first; keyboard-first
- **Acceptance criteria:**
  - Combobox ARIA pattern; axe clean
- **Status:** [ ] Not Started

### T-057: Transactions page
- **Backlog:** F-023
- **Branch:** `feature/SPR-004-FE-transactions`
- **Dependencies:** T-056
- **Contracts:** CON-001 §8; CON-002 §5
- **Blueprints:** BLU-006 tables; EVO-002 item 2
- **Deliverable:**
  - Virtualized list (`@tanstack/react-virtual` beyond 500 rows), filters in URL shown as chips, keyset 'load more', pending marker
- **Acceptance criteria:**
  - Filter state survives reload and back button
  - Screen reader announces row count changes
- **Status:** [ ] Not Started

### T-058: Transaction edit
- **Backlog:** F-024
- **Branch:** `feature/SPR-004-FE-transactions`
- **Dependencies:** T-057
- **Contracts:** CON-002 §5, §6
- **Blueprints:** BLU-006 §14 #3
- **Deliverable:**
  - Detail drawer: recategorize (Undo toast), notes, hide; 'Create rule from this' prefilled
- **Acceptance criteria:**
  - Undo restores the previous category via API
- **Status:** [ ] Not Started

### T-059: Bulk categorize
- **Backlog:** F-025
- **Branch:** `feature/SPR-004-FE-transactions`
- **Dependencies:** T-057
- **Contracts:** CON-002 §5
- **Blueprints:** —
- **Deliverable:**
  - Multi-select (checkbox + shift-range + keyboard), bulk action bar (1–200)
- **Acceptance criteria:**
  - Selection > 200 is prevented with explanation
- **Status:** [ ] Not Started

### T-060: Account register
- **Backlog:** F-027
- **Branch:** `feature/SPR-004-FE-transactions`
- **Dependencies:** T-057
- **Contracts:** CON-002 §4, §5
- **Blueprints:** BLU-004 §6.1
- **Deliverable:**
  - `/accounts/:id`: account header + transactions filtered to the account
- **Acceptance criteria:**
  - Cross-user/unknown id → NotFound page
- **Status:** [ ] Not Started

### T-061: Settings › Categories
- **Backlog:** F-028
- **Branch:** `feature/SPR-004-FE-transactions`
- **Dependencies:** T-056
- **Contracts:** CON-002 §6
- **Blueprints:** BLU-005 §1
- **Deliverable:**
  - Group/leaf management, kind + bucket selectors with glossary tooltips, archive, `category_in_use` handling
- **Acceptance criteria:**
  - Archive vs. delete explained in-place
- **Status:** [ ] Not Started

### T-062: Settings › Rules
- **Backlog:** F-029
- **Branch:** `feature/SPR-004-FE-transactions`
- **Dependencies:** T-056
- **Contracts:** CON-002 §6
- **Blueprints:** —
- **Deliverable:**
  - Rules CRUD; reorder via drag **and** keyboard (move up/down buttons); apply to history with result count
- **Acceptance criteria:**
  - Reorder sends the complete id set
- **Status:** [ ] Not Started

### T-063: CSV export
- **Backlog:** F-030
- **Branch:** `feature/SPR-004-FE-transactions`
- **Dependencies:** T-057
- **Contracts:** CON-002 §5 `export`
- **Blueprints:** —
- **Deliverable:**
  - Export dialog with date range (≤ 3 y) → file download
- **Acceptance criteria:**
  - Range > 3 y prevented client-side and handled server-side
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-056 | FE | [ ] | `feature/SPR-004-FE-transactions` | [ ] |
| T-057 | FE | [ ] | `feature/SPR-004-FE-transactions` | [ ] |
| T-058 | FE | [ ] | `feature/SPR-004-FE-transactions` | [ ] |
| T-059 | FE | [ ] | `feature/SPR-004-FE-transactions` | [ ] |
| T-060 | FE | [ ] | `feature/SPR-004-FE-transactions` | [ ] |
| T-061 | FE | [ ] | `feature/SPR-004-FE-transactions` | [ ] |
| T-062 | FE | [ ] | `feature/SPR-004-FE-transactions` | [ ] |
| T-063 | FE | [ ] | `feature/SPR-004-FE-transactions` | [ ] |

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
