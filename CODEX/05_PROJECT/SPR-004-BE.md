---
id: SPR-004-BE
title: "Transactions & Categorization"
type: how-to
status: PLANNING
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, backend]
related: [BCK-001, AGT-002-BE, CON-002, BLU-002, BLU-002-SD, BLU-003]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-004-BE delivers the transactions API with keyset paging, user categories (copied from templates), the categorizer with strict precedence, user rules, transfer matching, and CSV export. 7 tasks (T-049…T-055) for the Backend Developer (AGT-002-BE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-004-BE: Transactions & Categorization

**Phase:** 4 — Transactions & Categorization
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Backend Developer (AGT-002-BE)
**Dependencies:** SPR-003-BE CLOSED
**Contracts:** CON-002 §5, §6
**Sprint branch:** `feature/SPR-004-BE-transactions`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | XML doc comments on all public types/members; `backend/README.md` updated for any new setup step |
| **GOV-002** | AGT-002-BE §7 test matrix for every new file; coverage gates Domain ≥ 95% line+branch, overall ≥ 80%; cross-user 404 test per new route. **Sprint focus:** Precedence invariant property-tested: `user` > rule > provider map > uncategorized; a `user` category is never overwritten |
| **GOV-003** | v3.0.0 §9 (C#) + §15–§19; PR completes the §20 checklist; Mapperly only; `TimeProvider` only |
| **GOV-004** | All errors as RFC 9457 via the global handler with CON-001 §3.2 / CON-002 codes; no try/catch in controllers |
| **GOV-005** | Branch `feature/SPR-004-BE-transactions`. Commits `feat(SPR-004-BE): T-XXX …`. One PR per sprint + early contract-stub PR (EVO-002 item 3) |
| **GOV-006** | Serilog structured templates with `TraceId`/`UserId` (GUID); never secrets, tokens, passwords, or full account numbers |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; contract gaps → `EVO-` |
| **GOV-008** | Secrets only via user-secrets (dev) / Key Vault (prod); jobs are CLI commands, never in-process timers |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0` |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Backend Developer Tasks

### T-049: Contract stubs: transactions, categories, rules
- **Backlog:** CON-002 §5–§6
- **Branch:** `feature/SPR-004-BE-transactions`
- **Dependencies:** SPR-003-BE
- **Contracts:** CON-002 §5, §6
- **Blueprints:** —
- **Deliverable:**
  - DTOs + 501 controllers; regenerated `openapi.json`
  - Merged as an early **contract-stub PR** after Architect parity check (EVO-002 item 3) so the paired FE sprint can run `gen:api` on day one
- **Acceptance criteria:**
  - Architect parity check against CON-002
- **Status:** [ ] Not Started

### T-050: User categories
- **Backlog:** B-027
- **Branch:** `feature/SPR-004-BE-transactions`
- **Dependencies:** Stub PR
- **Contracts:** CON-002 §6
- **Blueprints:** BLU-002-SD §2
- **Deliverable:**
  - Per-user category set created from templates on email confirmation (and backfilled for existing users)
  - Categories API: 2-level CRUD, shape CHECK respected, duplicate name → 409, delete in use → `409 category_in_use`
- **Acceptance criteria:**
  - Backfill is idempotent
  - Migration recreates `ux_categories_name` as `NULLS NOT DISTINCT`; duplicate group names → 409 (EVO-004)
  - Group/leaf shape violations → 422
- **Status:** [ ] Not Started

### T-051: Categorizer + merchant normalizer
- **Backlog:** B-026
- **Branch:** `feature/SPR-004-BE-transactions`
- **Dependencies:** T-050
- **Contracts:** —
- **Blueprints:** BLU-003 §4.3; BLU-002-SD §3
- **Deliverable:**
  - Pure Domain `Categorizer` (precedence) and `MerchantNormalizer`; wired into the sync post-hook
  - Backfill categorizes existing uncategorized transactions once
- **Acceptance criteria:**
  - FsCheck: user-set categories are invariant under any rule/map combination
  - Plaid PFC map applied when no rule matches
- **Status:** [ ] Not Started

### T-052: Transactions API
- **Backlog:** B-025
- **Branch:** `feature/SPR-004-BE-transactions`
- **Dependencies:** T-051
- **Contracts:** CON-001 §8; CON-002 §5
- **Blueprints:** —
- **Deliverable:**
  - `GET` list (keyset cursor, filters), `GET` one, `PATCH` (category/notes/hidden; returns rule suggestion per DTO), `bulk-categorize` (1–200)
- **Acceptance criteria:**
  - Cursor stable under inserts; `limit` bounds enforced
  - Cross-user id → 404 on every route
- **Status:** [ ] Not Started

### T-053: Rules
- **Backlog:** B-028
- **Branch:** `feature/SPR-004-BE-transactions`
- **Dependencies:** T-051
- **Contracts:** CON-002 §6
- **Blueprints:** —
- **Deliverable:**
  - Rules CRUD, `PUT /rules/order` (complete set required), `apply` to history (skips `user`-categorized)
- **Acceptance criteria:**
  - Incomplete order set → 422
  - Apply reports exact `updatedCount`
- **Status:** [ ] Not Started

### T-054: Transfer matching
- **Backlog:** B-029
- **Branch:** `feature/SPR-004-BE-transactions`
- **Dependencies:** T-052
- **Contracts:** —
- **Blueprints:** BLU-003 §4.3
- **Deliverable:**
  - Domain `TransferMatcher` pairs opposite-sign transactions across the user's accounts within the BLU window; marks them `transfer` kind
- **Acceptance criteria:**
  - Property tests: never pairs across users; never pairs same-sign amounts
- **Status:** [ ] Not Started

### T-055: CSV export
- **Backlog:** B-030
- **Branch:** `feature/SPR-004-BE-transactions`
- **Dependencies:** T-052
- **Contracts:** CON-002 §5 `export`
- **Blueprints:** GOV-003 §15
- **Deliverable:**
  - `GET /transactions/export?from&to` (≤ 3 y), streamed `text/csv` attachment
- **Acceptance criteria:**
  - Cells beginning with `= + - @` are escaped (formula injection test)
  - Range > 3 y → 422
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-049 | BE | [ ] | `feature/SPR-004-BE-transactions` | [ ] |
| T-050 | BE | [ ] | `feature/SPR-004-BE-transactions` | [ ] |
| T-051 | BE | [ ] | `feature/SPR-004-BE-transactions` | [ ] |
| T-052 | BE | [ ] | `feature/SPR-004-BE-transactions` | [ ] |
| T-053 | BE | [ ] | `feature/SPR-004-BE-transactions` | [ ] |
| T-054 | BE | [ ] | `feature/SPR-004-BE-transactions` | [ ] |
| T-055 | BE | [ ] | `feature/SPR-004-BE-transactions` | [ ] |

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
