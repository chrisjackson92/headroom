---
id: EVO-004
title: "SPR-001-BE Findings — job_runs 'skipped', Companion Packages, Plaid Options Timing, Category Name Uniqueness"
type: proposal
status: APPROVED
owner: architect
agents: [architect, coder]
tags: [evolution, schema, dependencies, backend]
related: [BLU-002, BLU-003, SPR-001-BE, EVO-002, EVO-003]
created: 2026-12-10
updated: 2026-12-10
version: 1.0.0
---

> **BLUF:** The Backend Developer raised these in SPR-001-BE (sprint doc Blockers rows 2–14). The implementation already follows the most literal reading of BLU-002/BLU-003, so nothing is broken. Five items need a Human decision so the blueprints match the code; the other rows are accepted as implemented.

# EVO-004: SPR-001-BE Findings

## Item 1 — `job_runs.status` needs `'skipped'` (BLU-002 §3.18)

**The contradiction:**
- BLU-003 §8 and SPR-001-BE T-008 require a concurrent run to be *recorded as skipped*.
- BLU-002's CHECK allows only `running`/`succeeded`/`failed`.

**Today:** stored as `succeeded` with `detail.outcome = "skipped"`. Correct, but invisible to the admin job list (CON-002 §13) without parsing JSON.

**Proposal:**
- `CHECK (status IN ('running','succeeded','failed','skipped'))`, in a small migration in SPR-002-BE.
- `JobRunDto.status` gains `"skipped"`, a CON-002 §13 additive change.

## Item 2 — Ratify companion packages (BLU-003 §12)

| Package | Why |
|:--------|:----|
| `Microsoft.EntityFrameworkCore` | `IAppDbContext` in Application exposes `DbSet<T>` (BLU-003 §4.2, no repositories) |
| `Microsoft.Extensions.ApiDescription.Server` | Build-time generation of `backend/openapi.json` (GOV-008 §6) |
| `dotnet-ef` (local tool) | Migrations and the migration bundle used by CD (A-022) |
| `Testcontainers` (core) | Transitive core of `Testcontainers.PostgreSql` |
| `FsCheck.Xunit.v3` (replaces `FsCheck.Xunit`) | The xUnit v3 binding of the allowlisted FsCheck |
| `OpenTelemetry.Instrumentation.EntityFrameworkCore` **1.21.0-beta.2** | Allowlisted, but only a **prerelease** exists |

**Proposals:**
- **Rule:** official companions and required peers of allowlisted packages are pre-approved, mirroring EVO-003 item 2 for the frontend.
- **The prerelease exception:** allow the prerelease OTel EF instrumentation, pinned exactly. Dependabot upgrades it to stable when one ships. The alternative is to drop EF spans until a stable release (HTTP and ASP.NET spans remain).

## Item 3 — Plaid options are optional until SPR-003 (BLU-003 §10)

**Gap:** BLU-003 §10 marks `Plaid__Sandbox__*` as required.
- **Why that's a problem today:** with `ValidateOnStart`, the app would refuse to boot before any Plaid code exists or keys are issued.

**Proposal:**
- **SPR-003-BE T-037 makes the keys required.** Add this to its acceptance criteria.
- **Interim note in BLU-003 §10:** "required from SPR-003".

## Item 4 — Category name uniqueness at the group level (BLU-002 §3.7)

**Gap:** `ux_categories_name (user_id, parent_id, name)` treats NULL `parent_id` as distinct, which PostgreSQL does by default. So two **groups** with the same name are allowed. The blueprint's intent is one name per parent, top level included.

**Proposal:** declare the index `NULLS NOT DISTINCT` (PostgreSQL 15+, so within the 16+ floor). Ship the new migration in SPR-004-BE T-050, before user categories exist.

## Item 5 — Editorial: BLU-002 names EF Core 9 (should be 10)

GOV-008 A-3 moved the stack to .NET 10 / EF Core 10. This is a text fix only.

## Accepted as implemented (no blueprint change)

| Row | Topic | Disposition |
|:----|:------|:------------|
| FK indexes | 18 FK columns without an index (no speculative indexes rule) | Accepted. **SPR-008-BE T-094 hardening** reviews them against real query plans, especially cascade deletes on account deletion |
| `webhook_events` | NOT NULL without defaults | Accepted; the application sets the values |
| Manual income | Enforced by a CHECK | Accepted; this matches the blueprint's intent |
| Identity types | Live in Infrastructure; no passkeys table | Accepted. Identity is a framework concern, and passkeys are out of MVP scope |
| Test runner | VSTest mode so `dotnet test` + coverlet work on SDK 10 | Accepted |
| CA2100 suppression | Test-only `TestSql.cs`, justified | Accepted (GOV-003 §18 satisfied) |

---

## Decision Requested

Approve items 1–5, or specify changes. On approval:
- BLU-002 → v1.2.0 (items 1, 4, 5).
- BLU-003 → v1.2.0 (items 2, 3).
- CON-002 §13 gains the additive `skipped` status → v1.0.1.

---

**APPROVED by the Human, 2026-12-11.** Applied the same day; code changes are scheduled in SPR-002-BE/FE, SPR-003-BE (T-037) and SPR-004-BE (T-050).
