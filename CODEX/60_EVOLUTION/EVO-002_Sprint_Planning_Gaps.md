---
id: EVO-002
title: "Gaps Found During Sprint Planning — Idempotency Table, Dependency Allowlist, Branch/PR Rule, Carry Recalculation"
type: proposal
status: APPROVED
owner: architect
agents: [architect]
tags: [evolution, schema, dependencies, governance, budgeting]
related: [BLU-002, BLU-003, BLU-004, BLU-005, CON-001, GOV-003, GOV-005]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Decomposing the approved blueprints into sprint tasks exposed four gaps. Each needs Human approval:
> 1. A missing table for the idempotency guarantee CON-001 already promises.
> 2. An explicit dependency allowlist (GOV-003 §17 requires one), including 7 small new packages.
> 3. A contradiction I introduced between GOV-003 §19 and GOV-005 on branch/PR granularity, plus a contract-stub PR so backend and frontend sprints can run in parallel.
> 4. A clarification of *when* budget rollover is recalculated after past transactions change.
>
> **The sprint plan assumes approval.** The affected tasks are marked `⏳ EVO-002`.

---

## Item 1 — BLU-002 v1.1.0: add `idempotency_keys`

**Gap:** CON-001 §8 says replaying `POST /api/connections/exchange` with the same `Idempotency-Key` within 24 h "returns the original result". With scale-to-zero and up to 2 replicas, an in-memory cache cannot guarantee that.

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `user_id` | `UUID` | `PK (user_id, key)`, `FK → users ON DELETE CASCADE` | |
| `key` | `UUID` | `PK` | Client-generated |
| `request_hash` | `TEXT` | `NOT NULL` | SHA-256 of method + path + body. The same key with a different hash → `422 validation_failed` |
| `status_code` | `SMALLINT` | `NULL` | NULL while in flight (a concurrent replay → `409 conflict`) |
| `response_body` | `JSONB` | `NULL` | The original DTO; **never contains secrets** (the exchange response has none) |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL DEFAULT now()` | Purged after 24 h by `purge-retention` |

---

## Item 2 — Dependency Allowlist (BLU-003 §12 and BLU-004 §11, new sections)

GOV-003 §17 forbids dependencies that are not listed in BLU-003/BLU-004. Most are already named in the blueprint text; this makes the list explicit.

**Backend (already implied by BLU-003):**
- **Database:** `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`
- **API and validation:** `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore` (dev only), `FluentValidation`
- **Providers and Azure:** `Going.Plaid`, `Azure.Identity`, `Azure.Security.KeyVault.Keys`, `Azure.Communication.Email`
- **Resilience and observability:** `Microsoft.Extensions.Http.Resilience`, `Serilog.AspNetCore` (+ `Serilog.Formatting.Compact`), `OpenTelemetry.Extensions.Hosting` + ASP.NET/HTTP/EF instrumentation, `Azure.Monitor.OpenTelemetry.Exporter`
- **Mapping and analyzers:** `Riok.Mapperly`, `Microsoft.CodeAnalysis.BannedApiAnalyzers`, `SonarAnalyzer.CSharp`
- **Tests:** `xunit.v3`, `Shouldly`, `FsCheck.Xunit`, `Testcontainers.PostgreSql`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`, `NetArchTest.Rules`, `coverlet.collector`

**Backend (new):**
- `MailKit`: SMTP to Mailpit in local dev. `System.Net.Mail.SmtpClient` is marked not-recommended by Microsoft.

**Frontend (already implied by BLU-004/BLU-006):**
- **App:** `react`, `react-dom`, `react-router`, `@tanstack/react-query`, `openapi-fetch`, `openapi-typescript`, `react-hook-form`, `zod`, `@hookform/resolvers`, `recharts`, `react-plaid-link`, `date-fns`, `tailwindcss` (+ `@tailwindcss/vite`), Radix packages pulled in by shadcn
- **Build and lint:** `vite`, `typescript`, `eslint` + plugins per GOV-003 §13.3, `prettier`
- **Tests and tooling:** `vitest`, `@testing-library/*`, `msw`, `@playwright/test`, `@axe-core/playwright`, BLU-006 §15 tools

**Frontend (new):**

| Package | Why | License |
|:--------|:----|:--------|
| `lucide-react` | shadcn/ui's default icon set (status icons, nav) | ISC |
| `class-variance-authority`, `clsx`, `tailwind-merge` | Required by shadcn/ui component code | MIT |
| `sonner` | shadcn/ui's toast component (BLU-006 §9) | MIT |
| `qrcode.react` | Render the TOTP `otpauth://` URI as a QR code for MFA enrollment (manual key entry stays available) | ISC |
| `@tanstack/react-virtual` | Virtualize transaction lists over 500 rows (BLU-006 §10) | MIT |

---

## Item 3 — GOV-003 §19 alignment with GOV-005 §5.1

**Contradiction:**
- GOV-003 §19 (EVO-001 A-6, which I drafted) says "one sprint task per PR".
- GOV-005 §5.1 (approved lifecycle) says "**one agent, one branch per sprint**; granular commits, not granular branches".

**Proposed GOV-003 §19 text:**
- **Branches and PRs:** one branch and one PR per sprint per agent (`feature/SPR-003-BE-connections-sync`), per GOV-005 §5.1.
- **Commits:** each task is one or more commits in Conventional Commits form with the sprint as scope: `feat(SPR-003-BE): T-026 connections API`.
- **PR description:** lists the tasks completed, CON-/BLU- sections, SECURITY-CRITICAL files, and test evidence.
- **Contract-stub exception (new):** the first task of each backend sprint is a *contract-stub PR*. It contains only DTOs, controllers returning `501`, and the regenerated `openapi.json`, and merges early after the Architect checks it against CON-002.
  - **Why:** without it, the frontend sprint can't generate types for the routes it's building, so BE/FE would have to run in series and roughly double the calendar time.
  - **Effect:** the stubs make the contract executable on day one. Real implementations replace the 501s in the sprint PR.

---

## Item 4 — BLU-005 §3 clarification: when carry-over is recalculated

**Gap:**
- BLU-005 says "edits to past months trigger recalculation forward".
- CON-002 makes closed months read-only for **plans** (`409 month_closed`).
- But **transactions** in closed months can still change: recategorization, late-posting corrections, removed transactions from sync.

**Proposed rule:**
- **Nightly:** the `close-months` job recalculates the **entire carry chain** for every user whose transactions in a closed month changed since the last run. It detects this from `transactions.updated_at > budget_months.closed_at`, which needs no schema change. The job is idempotent.
- **Current month:** figures are always computed live.
- **UI:** shows "Rollover amounts update overnight after changes to past months" on closed months.

---

## Decision

**APPROVED by the Human, 2026-12-09.** All four items applied the same day (A-008).

## Decision Requested (original)

Approve items 1–4 (or specify changes). On approval:
- BLU-002 → v1.1.0
- BLU-003 → v1.1.0 (§12 allowlist)
- BLU-004 → v1.1.0 (§11 allowlist)
- GOV-003 → v3.0.1
- BLU-005 → v1.0.1 (§3 note)
