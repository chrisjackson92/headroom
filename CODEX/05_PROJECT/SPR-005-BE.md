---
id: SPR-005-BE
title: "Recurring, Goals, Sinking Funds & Spending Limits"
type: how-to
status: PLANNING
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, backend]
related: [BCK-001, AGT-002-BE, CON-002, BLU-002, BLU-003, BLU-005]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-005-BE delivers recurring/income detection (suggest-only), the recurring API with upcoming items, savings goals with contributions, sinking funds, and spending limits with live progress. 6 tasks (T-064…T-069) for the Backend Developer (AGT-002-BE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-005-BE: Recurring, Goals, Sinking Funds & Spending Limits

**Phase:** 5 — Recurring, Goals & Limits
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Backend Developer (AGT-002-BE)
**Dependencies:** SPR-004-BE CLOSED
**Contracts:** CON-002 §7, §9
**Sprint branch:** `feature/SPR-005-BE-recurring-goals`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | XML doc comments on all public types/members; `backend/README.md` updated for any new setup step |
| **GOV-002** | AGT-002-BE §7 test matrix for every new file; coverage gates Domain ≥ 95% line+branch, overall ≥ 80%; cross-user 404 test per new route. **Sprint focus:** RecurringDetector/CadenceClassifier property tests (weekly, biweekly, semi-monthly, monthly, annual; jittered dates and amounts) |
| **GOV-003** | v3.0.0 §9 (C#) + §15–§19; PR completes the §20 checklist; Mapperly only; `TimeProvider` only |
| **GOV-004** | All errors as RFC 9457 via the global handler with CON-001 §3.2 / CON-002 codes; no try/catch in controllers |
| **GOV-005** | Branch `feature/SPR-005-BE-recurring-goals`. Commits `feat(SPR-005-BE): T-XXX …`. One PR per sprint + early contract-stub PR (EVO-002 item 3) |
| **GOV-006** | Serilog structured templates with `TraceId`/`UserId` (GUID); never secrets, tokens, passwords, or full account numbers |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; contract gaps → `EVO-` |
| **GOV-008** | Secrets only via user-secrets (dev) / Key Vault (prod); jobs are CLI commands, never in-process timers |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0` |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Backend Developer Tasks

### T-064: Contract stubs: recurring, goals, sinking funds, limits
- **Backlog:** CON-002 §7, §9
- **Branch:** `feature/SPR-005-BE-recurring-goals`
- **Dependencies:** SPR-004-BE
- **Contracts:** CON-002 §7, §9
- **Blueprints:** —
- **Deliverable:**
  - DTOs + 501 controllers; regenerated `openapi.json`
  - Merged as an early **contract-stub PR** after Architect parity check (EVO-002 item 3) so the paired FE sprint can run `gen:api` on day one
- **Acceptance criteria:**
  - Architect parity check against CON-002
- **Status:** [ ] Not Started

### T-065: Recurring detection
- **Backlog:** B-031
- **Branch:** `feature/SPR-005-BE-recurring-goals`
- **Dependencies:** Stub PR
- **Contracts:** —
- **Blueprints:** BLU-003 §4.3, §8
- **Deliverable:**
  - Domain `RecurringDetector` + `CadenceClassifier`; `detect-recurring` job creates `suggested` items only
- **Acceptance criteria:**
  - Never auto-confirms; dismissed items are not re-suggested
  - Job idempotent
- **Status:** [ ] Not Started

### T-066: Recurring API
- **Backlog:** B-032
- **Branch:** `feature/SPR-005-BE-recurring-goals`
- **Dependencies:** T-065
- **Contracts:** CON-002 §7
- **Blueprints:** —
- **Deliverable:**
  - CRUD + confirm/dismiss via PATCH; `GET /recurring/upcoming?days=` (confirmed only, 1–90)
- **Acceptance criteria:**
  - Upcoming dates computed in the user's time zone (DST-crossing test)
- **Status:** [ ] Not Started

### T-067: Savings goals
- **Backlog:** B-033
- **Branch:** `feature/SPR-005-BE-recurring-goals`
- **Dependencies:** Stub PR
- **Contracts:** CON-002 §9
- **Blueprints:** BLU-005 §1.3
- **Deliverable:**
  - Goals CRUD, detail with contributions and projection, contributions add/delete (optional transaction link; conflict rules per CON-002)
- **Acceptance criteria:**
  - Progress and projected date match BLU-005 §1.3 rules
  - Achieved status set when target reached
- **Status:** [ ] Not Started

### T-068: Sinking funds
- **Backlog:** B-034
- **Branch:** `feature/SPR-005-BE-recurring-goals`
- **Dependencies:** Stub PR
- **Contracts:** CON-002 §9
- **Blueprints:** BLU-005 §1.1
- **Deliverable:**
  - Sinking funds CRUD; create also creates the `sinking` category; delete with `archiveCategory`
- **Acceptance criteria:**
  - Fund and category creation is atomic (single transaction)
- **Status:** [ ] Not Started

### T-069: Spending limits
- **Backlog:** B-035
- **Branch:** `feature/SPR-005-BE-recurring-goals`
- **Dependencies:** T-051 (SPR-004)
- **Contracts:** CON-002 §9
- **Blueprints:** —
- **Deliverable:**
  - Limits CRUD with current-period progress (spent excludes transfers)
- **Acceptance criteria:**
  - Period boundaries in user-local time
  - Progress values come from the server only
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-064 | BE | [ ] | `feature/SPR-005-BE-recurring-goals` | [ ] |
| T-065 | BE | [ ] | `feature/SPR-005-BE-recurring-goals` | [ ] |
| T-066 | BE | [ ] | `feature/SPR-005-BE-recurring-goals` | [ ] |
| T-067 | BE | [ ] | `feature/SPR-005-BE-recurring-goals` | [ ] |
| T-068 | BE | [ ] | `feature/SPR-005-BE-recurring-goals` | [ ] |
| T-069 | BE | [ ] | `feature/SPR-005-BE-recurring-goals` | [ ] |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| 1 | EVO-002 approval (idempotency table, allowlist, PR rule, carry recalculation) | Architect | EVO-002 | Resolved 2026-12-09 |

---

## Sprint Completion Criteria

- [ ] All tasks pass acceptance criteria
- [ ] All GOV compliance checks pass (Architect audit)
- [ ] All checks pass: `dotnet build backend/Headroom.sln -warnaserror && dotnet test backend/Headroom.sln && dotnet format backend/Headroom.sln --verify-no-changes`
- [ ] CI green on the sprint PR
- [ ] `backend/openapi.json` regenerated and matches CON-002 for this sprint's routes
- [ ] Architect audit complete (VER-001 checklist)
- [ ] No open `DEF-` reports against this sprint

---

## Audit Notes (Architect)

[Architect fills this in during audit.]

**Verdict:** PASS / FAIL
**Deploy approved:** YES / NO
