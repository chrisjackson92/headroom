---
id: SPR-008-BE
title: "Admin, Retention, Real Linking & Hardening"
type: how-to
status: PLANNING
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, backend]
related: [BCK-001, AGT-002-BE, CON-001, CON-002, BLU-003, GOV-008, RES-001]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-008-BE adds the admin API and `grant-admin` CLI, retention purge, the Plaid production path for the allowlisted owner (Plan A), and a hardening pass for performance and security. 5 tasks (T-090…T-094) for the Backend Developer (AGT-002-BE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-008-BE: Admin, Retention, Real Linking & Hardening

**Phase:** 8 — Admin, Hardening & Launch
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Backend Developer (AGT-002-BE)
**Dependencies:** SPR-007-BE CLOSED; Plaid Trial decision (PRJ-001 §9 #10) for T-093
**Contracts:** CON-002 §13 · CON-001 (all, hardening)
**Sprint branch:** `feature/SPR-008-BE-launch`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | XML doc comments on all public types/members; `backend/README.md` updated for any new setup step |
| **GOV-002** | AGT-002-BE §7 test matrix for every new file; coverage gates Domain ≥ 95% line+branch, overall ≥ 80%; cross-user 404 test per new route |
| **GOV-003** | v3.0.0 §9 (C#) + §15–§19; PR completes the §20 checklist; Mapperly only; `TimeProvider` only. **Sprint focus:** **SECURITY-CRITICAL**: admin, real linking, and hardening fixes reviewed by Architect + Human (A-055) |
| **GOV-004** | All errors as RFC 9457 via the global handler with CON-001 §3.2 / CON-002 codes; no try/catch in controllers |
| **GOV-005** | Branch `feature/SPR-008-BE-launch`. Commits `feat(SPR-008-BE): T-XXX …`. One PR per sprint + early contract-stub PR (EVO-002 item 3) |
| **GOV-006** | Serilog structured templates with `TraceId`/`UserId` (GUID); never secrets, tokens, passwords, or full account numbers |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; contract gaps → `EVO-` |
| **GOV-008** | Secrets only via user-secrets (dev) / Key Vault (prod); jobs are CLI commands, never in-process timers |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0` |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Backend Developer Tasks

### T-090: Contract stubs: admin
- **Backlog:** CON-002 §13
- **Branch:** `feature/SPR-008-BE-launch`
- **Dependencies:** SPR-007-BE
- **Contracts:** CON-002 §13
- **Blueprints:** —
- **Deliverable:**
  - DTOs + 501 controllers; regenerated `openapi.json`
  - Merged as an early **contract-stub PR** after Architect parity check (EVO-002 item 3) so the paired FE sprint can run `gen:api` on day one
- **Acceptance criteria:**
  - Architect parity check against CON-002
- **Status:** [ ] Not Started

### T-091: Admin API + grant-admin
- **Backlog:** B-043
- **Branch:** `feature/SPR-008-BE-launch`
- **Dependencies:** Stub PR
- **Contracts:** CON-002 §13
- **Blueprints:** BLU-003 §7, §8
- **Deliverable:**
  - `GET /admin/users`, `PUT /admin/users/{id}/real-linking` (audited), `GET /admin/jobs`; `grant-admin <email>` CLI (audited)
- **Acceptance criteria:**
  - Non-admin → 403 on every admin route
  - Toggle writes `real_linking_toggled` audit event
- **Status:** [ ] Not Started

### T-092: Retention purge
- **Backlog:** B-044
- **Branch:** `feature/SPR-008-BE-launch`
- **Dependencies:** Stub PR
- **Contracts:** —
- **Blueprints:** BLU-003 §8
- **Deliverable:**
  - Account deletion completes within 30 days (PRJ-001 §9 #12); Plaid token revoked on disconnect
  - `purge-retention` job: `audit_events` > 13 months (PRJ-001 §9 #12), `webhook_events` > 30 d, `job_runs` > 90 d, `idempotency_keys` > 24 h
- **Acceptance criteria:**
  - Boundary-date tests with FakeTimeProvider
  - Idempotent
- **Status:** [ ] Not Started

### T-093: Plaid production path (Plan A)
- **Backlog:** B-045
- **Branch:** `feature/SPR-008-BE-launch`
- **Dependencies:** T-091; Plaid approval
- **Contracts:** CON-002 §3
- **Blueprints:** BLU-003 §5, §10; RES-001
- **Deliverable:**
  - `Plaid:Production` options (optional), provider environment selection per connection, `realLinking` + MFA enforced end to end
- **Acceptance criteria:**
  - Without production keys configured, production link-token requests → clear Problem (`provider_unavailable`), app otherwise unaffected
  - If the Plaid Trial is declined this task is replaced via EVO (A-054)
- **Status:** [ ] Not Started

### T-094: Hardening
- **Backlog:** B-046
- **Branch:** `feature/SPR-008-BE-launch`
- **Dependencies:** T-091…T-093
- **Contracts:** CON-001 (all)
- **Blueprints:** BLU-003 §9
- **Deliverable:**
  - Auth hardening carried from the SPR-002 security review (A-024):
    - Encrypt authenticator (TOTP) keys at rest, using the BLU-002 KEK or Identity `ProtectPersonalData`; they are plaintext today.
    - Protect Data Protection keys at rest (`ProtectKeysWith…` via Key Vault); they are plaintext XML in `DataProtectionKeys` today.
    - Constant-work `forgot-password` (timing difference between known and unknown email).
    - Bound `RateLimitedSignInAudit`: one DB write per rejected request lets a flood fill `audit_events`; sample or cap per IP/email.
    - Decide whether `/openapi/v1.json` is served in Production.
  - Generated cross-user isolation test over the **entire** route table; index review from query plans; N+1 sweep; dependency vulnerability scan clean; fixes from A-055
- **Acceptance criteria:**
  - Every route returns 404 for another user's resource id
  - No High/Critical findings open
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-090 | BE | [ ] | `feature/SPR-008-BE-launch` | [ ] |
| T-091 | BE | [ ] | `feature/SPR-008-BE-launch` | [ ] |
| T-092 | BE | [ ] | `feature/SPR-008-BE-launch` | [ ] |
| T-093 | BE | [ ] | `feature/SPR-008-BE-launch` | [ ] |
| T-094 | BE | [ ] | `feature/SPR-008-BE-launch` | [ ] |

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
