---
id: SPR-008-FE
title: "Admin, Real Linking UX & Hardening"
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

> **BLUF:** Sprint SPR-008-FE delivers the admin page, the real-linking experience for allowlisted users, and a final accessibility, performance, and UX hardening pass. 3 tasks (T-095…T-097) for the Frontend Developer (AGT-002-FE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-008-FE: Admin, Real Linking UX & Hardening

**Phase:** 8 — Admin, Hardening & Launch
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Frontend Developer (AGT-002-FE)
**Dependencies:** SPR-007-FE CLOSED; SPR-008-BE contract-stub PR (T-090) merged
**Contracts:** CON-002 §3, §13
**Sprint branch:** `feature/SPR-008-FE-launch`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | TSDoc on exported components/hooks/utilities with `@example` → story |
| **GOV-002** | AGT-002-FE §7 test matrix; stories for every domain/chart component; Playwright + axe for each new flow |
| **GOV-003** | v3.0.0 §8 (React/TS, WCAG 2.2 AA) + §13 (ESLint) + §15–§19; PR completes §20; BLU-006 §14 self-check. **Sprint focus:** Full WCAG 2.2 AA sweep; Impeccable detector: zero error-level findings app-wide |
| **GOV-004** | Route error boundaries; all API errors via `problem.ts`; GOV.UK error summary + inline errors on forms |
| **GOV-005** | Branch `feature/SPR-008-FE-launch`. Commits `feat(SPR-008-FE): T-XXX …`. One PR per sprint (EVO-002 item 3) |
| **GOV-006** | No `console.*` in `src/` |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; missing API fields → `EVO-`, never cast around types |
| **GOV-008** | Same origin via Vite proxy; no CORS; `DO_NOT_TRACK=1`; Impeccable rules per BLU-006 §13.1 |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Frontend Developer Tasks

### T-095: Admin page
- **Backlog:** F-042
- **Branch:** `feature/SPR-008-FE-launch`
- **Dependencies:** T-090 merged
- **Contracts:** CON-002 §13
- **Blueprints:** BLU-004 §6.1
- **Deliverable:**
  - Users table (search, real-linking toggle with confirm), job runs table
- **Acceptance criteria:**
  - Hidden from non-admins; direct URL → 403 page
- **Status:** [ ] Not Started

### T-096: Real-linking UX
- **Backlog:** F-043
- **Branch:** `feature/SPR-008-FE-launch`
- **Dependencies:** T-093
- **Contracts:** CON-002 §3
- **Blueprints:** BLU-004 §4.3
- **Deliverable:**
  - Environment choice (Sandbox / Real) for allowlisted users; MFA-required gate linking to enrollment
- **Acceptance criteria:**
  - Non-allowlisted users never see the Real option
- **Status:** [ ] Not Started

### T-097: Hardening
- **Backlog:** F-044
- **Branch:** `feature/SPR-008-FE-launch`
- **Dependencies:** T-095, T-096
- **Contracts:** —
- **Blueprints:** BLU-006 §11, §12, §14
- **Deliverable:**
  - a11y sweep, empty/error state audit, keyboard shortcuts + `?` help dialog, bundle-size review against §12 budgets
- **Acceptance criteria:**
  - All E2E + axe + Storybook a11y + Lighthouse green
  - BLU-006 §14 self-check with no major issues
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-095 | FE | [ ] | `feature/SPR-008-FE-launch` | [ ] |
| T-096 | FE | [ ] | `feature/SPR-008-FE-launch` | [ ] |
| T-097 | FE | [ ] | `feature/SPR-008-FE-launch` | [ ] |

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
