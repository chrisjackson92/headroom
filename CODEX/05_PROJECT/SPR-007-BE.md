---
id: SPR-007-BE
title: "Demo Mode, Reports & Dashboard"
type: how-to
status: PLANNING
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, backend]
related: [BCK-001, AGT-002-BE, CON-002, BLU-002-SD, BLU-003, BLU-005, PRJ-001]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-007-BE delivers the deterministic 24-month demo profile with one-click demo login and nightly reset, the five server-computed reports, and the single-call dashboard (p95 < 300 ms). 4 tasks (T-082…T-085) for the Backend Developer (AGT-002-BE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-007-BE: Demo Mode, Reports & Dashboard

**Phase:** 7 — Demo, Reports & Dashboard
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Backend Developer (AGT-002-BE)
**Dependencies:** SPR-006-BE CLOSED
**Contracts:** CON-002 §1 (`demo`), §10, §11 · CON-001 §6 (demo limiter)
**Sprint branch:** `feature/SPR-007-BE-demo-reports`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | XML doc comments on all public types/members; `backend/README.md` updated for any new setup step |
| **GOV-002** | AGT-002-BE §7 test matrix for every new file; coverage gates Domain ≥ 95% line+branch, overall ≥ 80%; cross-user 404 test per new route. **Sprint focus:** Demo seed is deterministic (same seed → byte-identical data; snapshot test); reports verified against hand-computed fixtures |
| **GOV-003** | v3.0.0 §9 (C#) + §15–§19; PR completes the §20 checklist; Mapperly only; `TimeProvider` only |
| **GOV-004** | All errors as RFC 9457 via the global handler with CON-001 §3.2 / CON-002 codes; no try/catch in controllers |
| **GOV-005** | Branch `feature/SPR-007-BE-demo-reports`. Commits `feat(SPR-007-BE): T-XXX …`. One PR per sprint + early contract-stub PR (EVO-002 item 3) |
| **GOV-006** | Serilog structured templates with `TraceId`/`UserId` (GUID); never secrets, tokens, passwords, or full account numbers |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; contract gaps → `EVO-` |
| **GOV-008** | Secrets only via user-secrets (dev) / Key Vault (prod); jobs are CLI commands, never in-process timers |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0` |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Backend Developer Tasks

### T-082: Contract stubs: demo, reports, dashboard
- **Backlog:** CON-002 §1, §10–§11
- **Branch:** `feature/SPR-007-BE-demo-reports`
- **Dependencies:** SPR-006-BE
- **Contracts:** CON-002 §1, §10, §11
- **Blueprints:** —
- **Deliverable:**
  - DTOs + 501 controllers; regenerated `openapi.json`
  - Merged as an early **contract-stub PR** after Architect parity check (EVO-002 item 3) so the paired FE sprint can run `gen:api` on day one
- **Acceptance criteria:**
  - Architect parity check against CON-002
- **Status:** [ ] Not Started

### T-083: Demo profile, demo login, reset
- **Backlog:** B-040
- **Branch:** `feature/SPR-007-BE-demo-reports`
- **Dependencies:** Stub PR
- **Contracts:** CON-002 §1 `demo`; CON-001 §6
- **Blueprints:** BLU-002-SD §4
- **Deliverable:**
  - Deterministic seeder (24 months: accounts, transactions, recurring, budgets, goals, limits) relative to the frozen/current clock
  - `POST /auth/demo` (rate-limited 10/min) signs into the shared demo user; `reset-demo` job; `demo_restricted` on `notDemo` routes
- **Acceptance criteria:**
  - Seeder snapshot test with a fixed clock
  - Demo cannot change password, MFA, delete account, or link real accounts
- **Status:** [ ] Not Started

### T-084: Reports
- **Backlog:** B-041
- **Branch:** `feature/SPR-007-BE-demo-reports`
- **Dependencies:** Stub PR
- **Contracts:** CON-002 §10
- **Blueprints:** BLU-004 §7.3; BLU-005 §4
- **Deliverable:**
  - Spending by category, month-over-month (top 6 + Other, ≤ 10 explicit), year-over-year (monthly/ytd), income vs. expense, 50/30/20 lens — all server-computed; transfers excluded
- **Acceptance criteria:**
  - Series ordering: largest total first, Other last (BLU-004 §7.2 color-follows-entity)
  - Range limits → 422
- **Status:** [ ] Not Started

### T-085: Dashboard
- **Backlog:** B-042
- **Branch:** `feature/SPR-007-BE-demo-reports`
- **Dependencies:** T-084
- **Contracts:** CON-002 §11
- **Blueprints:** PRJ-001 §6
- **Deliverable:**
  - `GET /api/dashboard` aggregating STS, net worth tile, budget status, upcoming, goals, alerts in one call
- **Acceptance criteria:**
  - p95 < 300 ms on demo data locally (benchmark test with query count assertion; no N+1)
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-082 | BE | [ ] | `feature/SPR-007-BE-demo-reports` | [ ] |
| T-083 | BE | [ ] | `feature/SPR-007-BE-demo-reports` | [ ] |
| T-084 | BE | [ ] | `feature/SPR-007-BE-demo-reports` | [ ] |
| T-085 | BE | [ ] | `feature/SPR-007-BE-demo-reports` | [ ] |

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
