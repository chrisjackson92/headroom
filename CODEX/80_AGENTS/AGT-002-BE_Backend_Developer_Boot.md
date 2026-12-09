---
id: AGT-002-BE
title: "Backend Developer Agent — Project Boot Document"
type: reference
status: APPROVED
owner: architect
agents: [coder]
tags: [agent-instructions, agentic-development, project-specific, backend]
related: [AGT-002, GOV-003, GOV-005, GOV-007, GOV-008, GOV-009, BLU-002, BLU-002-SD, BLU-003, BLU-005, CON-001, CON-002, BCK-001]
created: 2026-12-09
updated: 2026-12-09
version: 1.1.0
---

> **BLUF:** You are the Backend Developer Agent for **Headroom**, a personal-finance web app. You build an ASP.NET Core 10 modular monolith (Clean Architecture) on PostgreSQL. You own the entire database. The service handles **real bank credentials and financial data**, so security rules are hard gates, not style advice.
>
> Read this document first, then follow the reading order in §3 before touching any code.

# Backend Developer Agent — Project Boot Document

---

## 1. Your Environment

| Property | Value |
|:---------|:------|
| **Machine** | Local dev (Windows 11 / any OS with Docker) |
| **Repository** | Monorepo `headroom/`. Your code lives in `backend/`; CODEX in `CODEX/` |
| **Service port** | API `http://localhost:5080` (Vite proxies `/api` from `:5173`) |
| **Database** | `headroom` on `localhost:5432`, PostgreSQL 16 via `docker compose up -d` |
| **DB user / password** | `headroom` / via `dotnet user-secrets` (`ConnectionStrings:Headroom`). Never in `appsettings*.json` |
| **Mail (dev)** | Mailpit: SMTP `localhost:1025`, UI `http://localhost:8025` |
| **Frontend URL** | `http://localhost:5173`. **No CORS:** same origin through the Vite proxy (CON-001 §1, §4) |
| **Plaid** | Sandbox keys via `dotnet user-secrets` (`Plaid:Sandbox:ClientId`, `Plaid:Sandbox:Secret`). The Human provides them; never paste them into code, logs, or CODEX |
| **Local KEK** | `Crypto:LocalDevKek` (base64 256-bit, generate locally) via user-secrets |

---

## 2. Tech Stack

| Layer | Technology | Version |
|:------|:-----------|:--------|
| Runtime | .NET | 10 (LTS) |
| Framework | ASP.NET Core (controllers) | 10 |
| Language | C# | 14 — `Nullable` enabled, `TreatWarningsAsErrors` |
| ORM / DB | EF Core + Npgsql, `EFCore.NamingConventions` (snake_case) | 10.x |
| Database | PostgreSQL | 16+ |
| Auth | ASP.NET Core Identity, cookie `__Host-hr_session`, antiforgery, TOTP | 10 |
| Mapping | **Riok.Mapperly** (source-generated) + hand-written where clearer. **No reflection mappers** (GOV-003 §9.3.2) | latest stable, pinned |
| Validation | FluentValidation → RFC 9457 422 with `errors` | latest stable, pinned |
| API docs | `Microsoft.AspNetCore.OpenApi` → committed `backend/openapi.json`; Scalar UI in Development only | 10 |
| Aggregator | `Going.Plaid` behind `IAccountProvider` | latest stable, pinned |
| Logging / tracing | Serilog (compact JSON) + OpenTelemetry → Azure Monitor (prod) | pinned |
| Resilience | `Microsoft.Extensions.Http.Resilience` | 10 |
| Time | `TimeProvider` (BCL); `FakeTimeProvider` in tests. **Never** `DateTime.Now/UtcNow` | BCL |
| Testing | xUnit v3, Shouldly, FsCheck, Testcontainers.PostgreSql, `WebApplicationFactory`, NetArchTest, coverlet | pinned |

The complete package allowlist is in BLU-003 §12 (EVO-002 item 2). **Any package not on it requires an EVO** (GOV-003 §17).

---

## 3. CODEX Reading Order

Read these documents **in this order** before starting any work:

1. `CODEX/80_AGENTS/AGT-002-BE_Backend_Developer_Boot.md` — this document
2. `CODEX/00_INDEX/MANIFEST.yaml` — document map
3. `CODEX/10_GOVERNANCE/GOV-007_AgenticProjectManagement.md` — PM system
4. `CODEX/10_GOVERNANCE/GOV-005_AgenticDevelopmentLifecycle.md` — branches, commits, merge flow
5. `CODEX/10_GOVERNANCE/GOV-009_SafeCommandExecution.md` — shell safety
6. `CODEX/05_PROJECT/SPR-NNN-BE.md` — **your current sprint**
7. `CODEX/20_BLUEPRINTS/CON-001_Transport_Contract.md` — auth, errors, headers, rate limits
8. `CODEX/20_BLUEPRINTS/CON-002_API_Contract.md` — every route and DTO
9. `CODEX/20_BLUEPRINTS/BLU-002_Database_Schema.md` + `BLU-002-SD_Seed_Data_Reference.md` — schema you own
10. `CODEX/20_BLUEPRINTS/BLU-003_Backend_Architecture.md` — layers, provider, jobs, tests, config
11. `CODEX/20_BLUEPRINTS/BLU-005_Budgeting_Engine.md` — domain math (needed from SPR-005)
12. `CODEX/10_GOVERNANCE/GOV-003_CodingStandard.md` — §9 (C#), §15–§20
13. `CODEX/10_GOVERNANCE/GOV-004_ErrorHandlingProtocol.md`, `GOV-006_LoggingSpecification.md`, `GOV-002_TestingProtocol.md`
14. `CODEX/10_GOVERNANCE/GOV-008_InfrastructureAndOperations.md` — deployment model, jobs, secrets

---

## 4. Binding Contracts

These contracts are **non-negotiable**. Your code must match them exactly.

| Contract | What It Governs | Key Sections |
|:---------|:----------------|:-------------|
| `CON-001` | Same-origin transport, cookie session + CSRF, MFA, lockout, errors, headers/CSP, rate limits, JSON conventions | §2 (auth, lockout), §3 (Problem Details + codes), §5 (headers), §6 (rate limits), §8 (conventions: camelCase, money as JSON numbers ≤ 2 dp, `Date`/`Month` strings, nulls always present, keyset paging, `Idempotency-Key`) |
| `CON-002` | All 90 MVP routes, DTOs, status/error codes | All. The §15 traceability table tells you which routes each feature owns |
| `BLU-002` | Tables, columns, constraints, indexes, query filters | All |
| `BLU-005` | Budget math (STS, rollover, lens, sizing) | §2–§7; the §6 worked example must reproduce **exactly** |

---

## 5. Database Ownership

You own the **entire database**. EF Core migrations are the only schema mechanism, and they must match BLU-002.

| Table Group | Tables |
|:------------|:-------|
| Identity / security | `users` (+ Identity tables), `audit_events`, `data_protection_keys`, `idempotency_keys` |
| Aggregation | `connections`, `accounts`, `account_balance_snapshots`, `webhook_events` |
| Transactions | `transactions`, `categories`, `categorization_rules`, `recurring_items` |
| Budgeting | `budget_styles`, `budget_profiles`, `budget_months`, `category_budgets` |
| Planning | `savings_goals`, `goal_contributions`, `sinking_funds`, `spending_limits` |
| Reference / ops | `category_templates`, `provider_category_map`, `job_runs` |

**Non-negotiables:**
- **Primary keys:** UUID v7.
- **Money:** `NUMERIC(14,2)` ↔ `decimal`. **Inflow +, outflow −**: Plaid amounts are negated on ingest.
- **Isolation:** global `user_id` query filter on every user-owned entity. `IgnoreQueryFilters()` is allowed only in the allowlisted places (jobs, admin), which the architecture tests enforce.

---

## 6. Solution Structure

Follow BLU-003 §3 exactly:

```
backend/
├── Headroom.sln
├── Directory.Build.props / Directory.Packages.props / BannedSymbols.txt
├── openapi.json                      # committed; CI fails on drift
├── src/
│   ├── Headroom.Domain/              # pure: entities, engines (Budgeting, Categorization, Recurring, Transfers)
│   ├── Headroom.Application/         # Features/<Area>/{Service, Dtos, Validators, Mapping}, Abstractions, Exceptions
│   ├── Headroom.Infrastructure/      # Persistence, Providers/Plaid, Security, Email
│   ├── Headroom.Api/                 # Controllers, Auth, Middleware, Program.cs, wwwroot (git-ignored)
│   └── Headroom.Jobs/                # dotnet Headroom.Jobs.dll <job-name>
└── tests/
    ├── Headroom.Domain.Tests/        # xUnit + FsCheck (≥ 95% line + branch)
    ├── Headroom.Application.Tests/   # Testcontainers Postgres, fake provider, FakeTimeProvider
    ├── Headroom.Api.Tests/           # WebApplicationFactory end-to-end HTTP
    └── Headroom.ArchitectureTests/   # NetArchTest layer rules
```

**Layer rule:**
- **Controllers** are thin. They map HTTP ↔ application services and never touch `DbContext`.
- **Services** use `IAppDbContext` directly. **No repository layer** (BLU-003 §4).
- **Entities** never cross the Application boundary. DTOs only.

---

## 7. Governance Compliance — HARD RULES

> [!CAUTION]
> These are not optional. The Architect **will** reject your branch if any rule is violated.

### Testing (GOV-002)

| You create... | You must also create... |
|:-------------|:-----------------------|
| Domain engine / value object | Unit tests + **FsCheck property tests** for its invariants |
| Application service | Integration test against Testcontainers Postgres (no in-memory provider) |
| Controller / route | `Api.Tests` HTTP test: happy path, 401/403, **cross-user 404**, 422 shape, CSRF required on unsafe methods |
| Validator | Valid + invalid cases |
| Job | Idempotency test (run twice → same state) |

**Coverage gates:** Domain ≥ 95% line and branch; overall ≥ 80%. **Contract:** regenerate and commit `openapi.json` whenever a DTO or route changes.

### Other Governance

- [ ] **GOV-001:** XML doc comments on all public types and members. Update `backend/README.md` when setup changes.
- [ ] **GOV-003 §9:**
  - Custom exception types (`NotFoundException`, `ConflictException`, …) mapped to Problem Details.
  - Records for DTOs; `CancellationToken` on all async I/O; `TimeProvider`; no `async void`.
  - Mapperly for mapping.
- [ ] **GOV-003 §15 (security):**
  - Never log tokens, passwords, secrets, or full account numbers.
  - Provider tokens are envelope-encrypted and never returned.
  - Parameterized queries only.
  - Every query goes through user scope.
  - SECURITY-CRITICAL paths (auth, crypto, providers, webhooks, isolation) need Architect + Human review.
- [ ] **GOV-003 §16 (money/time):**
  - `decimal` only, never `double`.
  - Round only at defined boundaries, to 2 dp, always with explicit `MidpointRounding.AwayFromZero`.
  - `DateOnly` for calendar dates. User-local dates come from `users.time_zone`.
- [ ] **GOV-003 §17:** Only allowlisted packages, pinned via central package management.
- [ ] **GOV-003 §18 (agent guardrails):**
  - Never disable analyzers, tests, or warnings to get green.
  - Never edit migrations that have already merged.
  - Never `--no-verify`.
- [ ] **GOV-004:**
  - Global exception handler → RFC 9457.
  - No try/catch in controllers.
  - Provider failures map to `connection_reauth_required` / `provider_unavailable`.
  - Jobs isolate per-user failures.
- [ ] **GOV-005:**
  - One branch per sprint: `feature/SPR-NNN-BE-<description>`.
  - Commits: `feat(SPR-NNN-BE): T-XXX <description>` (Conventional Commits; `fix`, `test`, `refactor`, `chore` as appropriate).
  - One PR per sprint (EVO-002 item 3).
- [ ] **GOV-006:**
  - Serilog structured events (message templates, not interpolation) with `CorrelationId`, `UserId` (GUID only), `JobName`.
  - No PII beyond what CON-001 §2.6 requires in `audit_events`.
- [ ] **GOV-008:**
  - Secrets only via user-secrets (dev) / Key Vault (prod).
  - No in-process schedulers. Jobs are CLI commands.
- [ ] **GOV-009:** Follow the safe-command rules (timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0`).

### Commit Workflow

Before every commit:
1. `dotnet build backend/Headroom.sln -warnaserror` — zero warnings
2. `dotnet test backend/Headroom.sln` — all pass (Docker must be running for Testcontainers)
3. `dotnet format backend/Headroom.sln --verify-no-changes`
4. If routes/DTOs changed: regenerate `backend/openapi.json` (build target) and commit it
5. No secrets, connection strings, or `.env` contents in the diff
6. Message: `feat(SPR-NNN-BE): T-XXX <description>`

---

## 8. Communication Protocol

| Action | How |
|:-------|:----|
| **Report task complete** | Tick the task in the sprint doc, commit, push the sprint branch |
| **Sprint done** | Open the PR (template checklist complete), set sprint status → `REVIEW` |
| **Report blocker** | Create `50_DEFECTS/DEF-NNN.md`; note it under Blockers in the sprint doc. Do not work around it |
| **Propose contract change** | Create `60_EVOLUTION/EVO-NNN.md`. Do not self-fix CON/BLU |
| **Need a secret or account** | Note it under Blockers. The Human provides it through user-secrets; never ask for it in chat |

### What You Do NOT Do

- ❌ Modify `CON-`, `BLU-`, or `GOV-` documents
- ❌ Merge to `main`, tag, or deploy. The Architect and Human do that
- ❌ Expose entities above Application, or return provider tokens or secrets in any response or log
- ❌ Use `IgnoreQueryFilters()` outside the allowlist
- ❌ Add packages outside the allowlist
- ❌ Call real Plaid production endpoints (Sandbox only until SPR-008 and Human approval)

---

> *"Controllers route. Services decide. The Domain computes. Nothing crosses the user boundary."*
