---
id: SPR-006-BE
title: "Budget Engine — Safe-to-Spend, Rollover, Lens, Wizard"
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

> **BLUF:** Sprint SPR-006-BE implements BLU-005: pure Domain engines (Safe-to-Spend, rollover, style sizing, 50/30/20 lens), the budget API, the starter wizard, and the `close-months` job with carry-chain recalculation. 5 tasks (T-074…T-078) for the Backend Developer (AGT-002-BE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-006-BE: Budget Engine — Safe-to-Spend, Rollover, Lens, Wizard

**Phase:** 6 — Budget Engine
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Backend Developer (AGT-002-BE)
**Dependencies:** SPR-005-BE CLOSED; EVO-002 approved (item 4)
**Contracts:** CON-002 §8
**Sprint branch:** `feature/SPR-006-BE-budget-engine`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | XML doc comments on all public types/members; `backend/README.md` updated for any new setup step |
| **GOV-002** | AGT-002-BE §7 test matrix for every new file; coverage gates Domain ≥ 95% line+branch, overall ≥ 80%; cross-user 404 test per new route. **Sprint focus:** BLU-005 §6 worked example reproduced **to the cent**; every §7 edge case has a named test; FsCheck invariants from BLU-003 §9. Domain coverage ≥ 95% line + branch |
| **GOV-003** | v3.0.0 §9 (C#) + §15–§19; PR completes the §20 checklist; Mapperly only; `TimeProvider` only |
| **GOV-004** | All errors as RFC 9457 via the global handler with CON-001 §3.2 / CON-002 codes; no try/catch in controllers |
| **GOV-005** | Branch `feature/SPR-006-BE-budget-engine`. Commits `feat(SPR-006-BE): T-XXX …`. One PR per sprint + early contract-stub PR (EVO-002 item 3) |
| **GOV-006** | Serilog structured templates with `TraceId`/`UserId` (GUID); never secrets, tokens, passwords, or full account numbers |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; contract gaps → `EVO-` |
| **GOV-008** | Secrets only via user-secrets (dev) / Key Vault (prod); jobs are CLI commands, never in-process timers |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0` |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Backend Developer Tasks

### T-074: Contract stubs: budget
- **Backlog:** CON-002 §8
- **Branch:** `feature/SPR-006-BE-budget-engine`
- **Dependencies:** SPR-005-BE
- **Contracts:** CON-002 §8
- **Blueprints:** —
- **Deliverable:**
  - DTOs + 501 controllers; regenerated `openapi.json`
  - Merged as an early **contract-stub PR** after Architect parity check (EVO-002 item 3) so the paired FE sprint can run `gen:api` on day one
- **Acceptance criteria:**
  - Architect parity check against CON-002
- **Status:** [ ] Not Started

### T-075: Budget Domain engines
- **Backlog:** B-036
- **Branch:** `feature/SPR-006-BE-budget-engine`
- **Dependencies:** Stub PR
- **Contracts:** —
- **Blueprints:** BLU-005 §2–§7; BLU-003 §4.3, §9
- **Deliverable:**
  - `SafeToSpendCalculator`, `RolloverCalculator` (none / surplus / surplusAndDeficit), `StyleSizer`, `FiftyThirtyTwentyLens` — pure, `decimal`, `TimeProvider`-free inputs
- **Acceptance criteria:**
  - §6 worked example exact
  - Invariants: STS + flexible spent + committed = income + carry-in; `none` never carries; sized limits ≤ room
- **Status:** [ ] Not Started

### T-076: Budget API
- **Backlog:** B-037
- **Branch:** `feature/SPR-006-BE-budget-engine`
- **Dependencies:** T-075
- **Contracts:** CON-002 §8
- **Blueprints:** BLU-005
- **Deliverable:**
  - Styles, profile get/put, month get (projection for unpersisted months; **GET never writes**), line put, income override, copy-previous, safe-to-spend
- **Acceptance criteria:**
  - Closed month writes → `409 month_closed`
  - GET on an unpersisted month creates no rows (test)
- **Status:** [ ] Not Started

### T-077: Starter wizard API
- **Backlog:** B-038
- **Branch:** `feature/SPR-006-BE-budget-engine`
- **Dependencies:** T-075
- **Contracts:** CON-002 §8 wizard
- **Blueprints:** BLU-005 §4.1, §5
- **Deliverable:**
  - `proposal` (preset id or custom %), `suggest-style` (from history), `apply` (creates profile + month plan)
- **Acceptance criteria:**
  - Custom percentages must sum to 100 → else 422
  - Apply is atomic
- **Status:** [ ] Not Started

### T-078: Month close + carry-chain recalculation
- **Backlog:** B-039
- **Branch:** `feature/SPR-006-BE-budget-engine`
- **Dependencies:** T-076
- **Contracts:** —
- **Blueprints:** BLU-005 §3; BLU-003 §8; EVO-002 item 4
- **Deliverable:**
  - `close-months` job: close ended months in user-local time; compute `carry_in`; recalculate the full chain for users whose closed-month transactions changed since `closed_at`
- **Acceptance criteria:**
  - Idempotent
  - Recategorizing a transaction in a closed month changes the next run's carry-in correctly (FakeTimeProvider)
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-074 | BE | [ ] | `feature/SPR-006-BE-budget-engine` | [ ] |
| T-075 | BE | [ ] | `feature/SPR-006-BE-budget-engine` | [ ] |
| T-076 | BE | [ ] | `feature/SPR-006-BE-budget-engine` | [ ] |
| T-077 | BE | [ ] | `feature/SPR-006-BE-budget-engine` | [ ] |
| T-078 | BE | [ ] | `feature/SPR-006-BE-budget-engine` | [ ] |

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
