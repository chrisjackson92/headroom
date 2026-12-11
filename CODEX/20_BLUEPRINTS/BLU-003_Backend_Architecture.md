---
id: BLU-003
title: "Backend Architecture Blueprint — Headroom"
type: reference
status: APPROVED
owner: architect
agents: [developer, tester]
tags: [architecture, backend, api]
related: [PRJ-001, BLU-002, BLU-005, CON-001, CON-002, GOV-003, GOV-004, GOV-006, GOV-008, RES-001, EVO-002]
created: 2026-12-09
updated: 2026-12-12
version: 1.2.1
---

> **BLUF:** The backend is a **.NET 10 (LTS) ASP.NET Core modular monolith** in Clean Architecture layers: Domain → Application → Infrastructure → Api/Jobs.
> - **Budgeting math** (BLU-005), categorization, and recurring detection are **pure, deterministic Domain code** with property-based tests.
> - **Banks and brokerages** sit behind `IAccountProvider`.
> - **The same container** serves the API, the built SPA, and (with a different entrypoint) the scheduled jobs.

# Backend Architecture Blueprint

> **APPROVED by the Human on 2026-12-09.** v1.0.1 (2026-12-09): `IClock` replaced by BCL `TimeProvider` (EVO-001 U-7, approved). v1.0.2 (2026-12-09): Mapperly adopted for 1:1 mappings (EVO-001 C-2).

> **"Domain decides. Application orchestrates. Infrastructure talks to the world. Api only translates."**

---

## 1. Overview

### 1.1 Design Decisions

| Decision | Choice | Rationale |
|:---------|:-------|:----------|
| Runtime | **.NET 10 LTS**, C# 14, ASP.NET Core 10 | Current LTS (supported to Nov 2028). Supersedes ".NET 9" in PRJ-001 §8 |
| Pattern | **Modular monolith, Clean Architecture** (4 projects + Jobs) | One deployable fits the budget; layer boundaries are enforced by project references and architecture tests |
| API style | REST + JSON, **controllers** (not minimal APIs) | Clear grouping, attribute-based auth and rate-limit policies, familiar to .NET reviewers |
| Data access | EF Core 10 + Npgsql. Application depends on `IAppDbContext` (DbSets + `SaveChangesAsync`). **No generic repository** | DbContext already is a unit of work and repository. Testability comes from Testcontainers against real Postgres, not mocks of EF |
| Entity/DTO separation | Entities live in Domain and never leave Application. Controllers receive and return DTOs (`record` types) | Contract stability; no over-posting |
| Mapping | **Mapperly** (`Riok.Mapperly`, Apache-2.0 source generator) for 1:1 entity → DTO mappings and EF `IQueryable` projections. **Hand-written** `ToDto()` for computed DTOs (STS, budget lines, reports, goal progress). Reflection-based mappers (AutoMapper, Mapster runtime mode) are **forbidden** | Build-time errors on unmapped or renamed members (`RMG` diagnostics as errors); zero runtime cost; generated code is debuggable. Decided by the Architect per the Human's delegation (EVO-001 C-2) |
| Validation | FluentValidation (request DTOs), run by an endpoint filter → 422 | Declarative and testable |
| Errors | Typed exceptions → global `IExceptionHandler` → RFC 9457 (CON-001 §3) | One place maps errors to HTTP |
| Auth | ASP.NET Core Identity, cookie scheme (CON-001 §2), TOTP, progressive lockout | |
| Authorization | Fallback policy = authenticated. Named policies `Admin`, `RealLinking` (MFA enrolled + `real_linking_enabled`), `NotDemo` | |
| External services | All behind interfaces in Application, implemented in Infrastructure: `IAccountProvider`, `IEmailSender`, `IKeyWrapper`, `IPwnedPasswordChecker`. Time comes from the BCL **`TimeProvider`** | Swappable and fakeable; `FakeTimeProvider` makes date math testable |
| Plaid client | `Going.Plaid` NuGet (community .NET SDK; Plaid has no official .NET SDK), wrapped by `PlaidProvider` | Typed models. If the package lags the API, raw `HttpClient` calls inside `PlaidProvider` are acceptable |
| Resilience | `Microsoft.Extensions.Http.Resilience` (retry with jitter, circuit breaker, timeout) on provider HttpClients | |
| Logging | Serilog → structured JSON (GOV-006) + OpenTelemetry traces/metrics → Application Insights. Destructuring policy redacts tokens, emails, amounts | |
| OpenAPI | `Microsoft.AspNetCore.OpenApi` document at `/openapi/v1.json`; Scalar UI in Development only. The document is committed and drift-checked in CI | Contract-first per GOV-008 §6 |
| Time | All "now" via `TimeProvider`; the user's "today" is derived from `users.time_zone` | BLU-005 month boundaries |

### 1.2 Data Flow

```
HTTP → ForwardedHeaders → ExceptionHandler → SecurityHeaders → Authentication → RateLimiter → Authorization → Antiforgery
     → Controller (bind DTO, validate) → Application service (orchestrate, authorize ownership via query filter)
     → Domain (pure calculations) ↔ IAppDbContext / IAccountProvider / IEmailSender
     → DTO → JSON
```

**The Hard Rules:**
1. **Domain has zero dependencies** on EF, ASP.NET, HTTP, or the system clock. Pure C#.
2. **EF entities and provider SDK types never cross the Application boundary.** Controllers see DTOs only.
3. **Every money calculation lives in Domain** and is covered by unit and property tests. Controllers and the frontend never compute totals.
4. **No user ID from the client is ever trusted.** The current user comes from `ICurrentUser` (claims), and the EF global query filter scopes every user-owned table.

---

## 2. Architecture Diagram

```mermaid
graph TD
    subgraph Api["Headroom.Api (ASP.NET Core)"]
        MW[Middleware: headers, rate limit, auth, antiforgery, problem details]
        CTRL[Controllers]
        SPA[Static SPA files + index.html fallback]
        WH[Webhook endpoints]
    end
    subgraph Jobs["Headroom.Jobs (console entrypoint)"]
        JR[Job runner: sync-connections, snapshot-balances, close-months, detect-recurring, reset-demo, purge-retention, grant-admin]
    end
    subgraph App["Headroom.Application"]
        SVC[Services: Auth, Connections, Sync, Transactions, Budget, Goals, Reports, Dashboard, Admin]
        PORTS[Ports: IAppDbContext, IAccountProvider, IEmailSender, IKeyWrapper, ICurrentUser, TimeProvider (BCL)]
    end
    subgraph Dom["Headroom.Domain"]
        ENT[Entities + value objects]
        ENG[Engines: SafeToSpend, Rollover, StyleSizer, Lens, Categorizer, RecurringDetector, TransferMatcher]
    end
    subgraph Infra["Headroom.Infrastructure"]
        EF[EF Core DbContext + migrations]
        PROV[Providers: Plaid, SimpleFIN V2, Schwab V2]
        CRYPTO[Envelope encryption: Key Vault]
        MAIL[Email: ACS / Mailpit]
    end
    MW --> CTRL --> SVC
    WH --> SVC
    JR --> SVC
    SVC --> ENG
    SVC --> PORTS
    EF -.implements.-> PORTS
    PROV -.implements.-> PORTS
    CRYPTO -.implements.-> PORTS
    MAIL -.implements.-> PORTS
    EF --> PG[(PostgreSQL)]
    PROV --> EXT[Plaid / SimpleFIN / Schwab]
    CRYPTO --> KV[Azure Key Vault]
```

---

## 3. Solution Structure

```
backend/
├── Headroom.sln
├── Directory.Build.props          # net10.0, Nullable=enable, TreatWarningsAsErrors, analyzers (GOV-003)
├── Directory.Packages.props       # Central package management
├── src/
│   ├── Headroom.Domain/           # No package references except none/BCL
│   │   ├── Entities/              # User-owned aggregates (Account, Transaction, Category, …)
│   │   ├── Budgeting/             # SafeToSpendCalculator, RolloverCalculator, StyleSizer, FiftyThirtyTwentyLens
│   │   ├── Categorization/        # Categorizer (precedence), MerchantNormalizer
│   │   ├── Recurring/             # RecurringDetector, CadenceClassifier
│   │   ├── Transfers/             # TransferMatcher
│   │   └── Common/                # Money helpers, BudgetMonth value object, enums
│   ├── Headroom.Application/      # → Domain
│   │   ├── Abstractions/          # IAppDbContext, IAccountProvider, IEmailSender, IKeyWrapper, ICurrentUser, TimeProvider (BCL)
│   │   ├── Features/<Area>/       # <Area>Service.cs, Dtos.cs, Validators.cs, Mapping.cs
│   │   └── Exceptions/            # NotFoundException, ConflictException, DomainValidationException, ProviderReauthRequiredException, …
│   ├── Headroom.Infrastructure/   # → Application
│   │   ├── Persistence/           # AppDbContext, Configurations/, Migrations/, Seed/
│   │   ├── Providers/Plaid/       # PlaidProvider, PlaidWebhookVerifier, PlaidMapper (sign flip!)
│   │   ├── Security/              # EnvelopeEncryptor, KeyVaultKeyWrapper, PwnedPasswordChecker
│   │   ├── Email/                 # AcsEmailSender, SmtpEmailSender (dev), templates
│   │   └── DependencyInjection.cs
│   ├── Headroom.Api/              # → Application, Infrastructure
│   │   ├── Controllers/
│   │   ├── Auth/                  # Progressive lockout handler, cookie events, policies
│   │   ├── Middleware/            # SecurityHeaders, ProblemDetails mapping
│   │   ├── wwwroot/               # SPA build output (copied in Docker build; git-ignored)
│   │   └── Program.cs
│   └── Headroom.Jobs/             # → Application, Infrastructure. `dotnet Headroom.Jobs.dll <job>`
└── tests/
    ├── Headroom.Domain.Tests/         # xUnit + FsCheck property tests
    ├── Headroom.Application.Tests/    # Services with Testcontainers Postgres + fakes for providers/email/clock
    ├── Headroom.Api.Tests/            # WebApplicationFactory end-to-end HTTP (auth, lockout, isolation, problem details)
    └── Headroom.ArchitectureTests/    # NetArchTest: layer dependency rules
```

**Docker:** one multi-stage `Dockerfile` at the repo root builds the frontend (Node stage) and copies `dist/` into `Headroom.Api/wwwroot`, then publishes Api and Jobs into the same runtime image (`mcr.microsoft.com/dotnet/aspnet:10.0`, non-root user).
- **API entrypoint:** `dotnet Headroom.Api.dll`
- **Job entrypoint:** `dotnet Headroom.Jobs.dll <job-name>`

---

## 4. Layer Contracts

### 4.1 Controllers

1. Thin: bind, call one service method, return a result. No business logic, no `DbContext`.
2. DTOs only. `[ProducesResponseType]` on every action (drives OpenAPI).
3. Route attributes match CON-002 exactly.

```csharp
[ApiController, Route("api/goals")]
public sealed class GoalsController(IGoalService goals) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<GoalDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(CreateGoalRequest request, CancellationToken ct)
    {
        var goal = await goals.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = goal.Id }, goal);
    }
}
```

### 4.2 Application Services

1. One service per feature area. Async. Accept a request DTO, return a response DTO.
2. Load entities through `IAppDbContext` (query filter guarantees ownership). Missing → `NotFoundException` (also for other users' IDs → 404).
3. Delegate calculations to Domain engines; persist; map to DTO.
4. Throw typed exceptions, never HTTP results.
5. Reads use `AsNoTracking()` and projections. No lazy loading (disabled globally).

```csharp
public async Task<SafeToSpendDto> GetSafeToSpendAsync(CancellationToken ct)
{
    var today = time.TodayFor(currentUser.TimeZone);    // extension on TimeProvider
    var inputs = await budgetInputs.LoadAsync(BudgetMonth.Of(today), ct);   // projections only
    var result = SafeToSpendCalculator.Calculate(inputs, today);             // pure Domain
    return result.ToDto();
}
```

### 4.3 Domain Engines

Pure static or immutable classes. Inputs are records, outputs are records. No I/O, no `DateTime.Now`. Each engine maps to a BLU-005 section, and its tests cite that section.

| Engine | Spec |
|:-------|:-----|
| `ExpectedIncomeCalculator` | BLU-005 §2.1 |
| `SafeToSpendCalculator` | BLU-005 §2.2–2.5 |
| `RolloverCalculator` | BLU-005 §3 |
| `StyleSizer` | BLU-005 §5.1 |
| `FiftyThirtyTwentyLens` | BLU-005 §4 |
| `Categorizer` | PRJ-001 §5.3 precedence: user > rule > history > provider map > none |
| `RecurringDetector` | PRJ-001 §5.5. Same `merchant_key`; ≥ 3 occurrences (≥ 2 for annual); interval within cadence tolerance; amount within `amount_tolerance_pct` |
| `TransferMatcher` | Opposite amounts within ±$0.01 across two of the user's accounts within 3 days → shared `transfer_pair_id`, both legs categorized `transfers.internal` unless user-set |

### 4.4 Persistence

1. Configuration via `IEntityTypeConfiguration<T>`, one per table, matching BLU-002 exactly (names, types, CHECKs, indexes).
2. Global query filter `e => e.UserId == currentUser.Id` on every user-owned entity. Jobs run with an explicit `SystemContext` that uses `IgnoreQueryFilters()` **only** inside job services, and every such usage is listed in an architecture test allowlist.
3. Sync upserts use `ON CONFLICT` via raw SQL or EF `ExecuteUpdate` for performance; parameterized only.

---

## 5. Provider Integration (`IAccountProvider`)

```csharp
public interface IAccountProvider
{
    ProviderCode Code { get; }                                     // plaid | simplefin | schwab
    Task<LinkSession> CreateLinkSessionAsync(LinkRequest req, CancellationToken ct);           // Plaid link_token (new or update mode)
    Task<LinkResult> CompleteLinkAsync(CompleteLinkRequest req, CancellationToken ct);         // exchange → credential + institution + accounts
    Task<SyncBatch> SyncAsync(ProviderCredential cred, string? cursor, CancellationToken ct);   // added/modified/removed tx + account balances + next cursor
    Task<IReadOnlyList<HoldingSnapshot>> GetHoldingsAsync(ProviderCredential cred, CancellationToken ct); // investments (balance-only providers return empty)
    Task RevokeAsync(ProviderCredential cred, CancellationToken ct);                           // Plaid /item/remove
}
```

**Normalization contract (every adapter):**
- Outflow negative, inflow positive (**Plaid: negate**).
- `merchant_key` via `MerchantNormalizer`.
- Account `classification` derived from type.
- Provider error codes mapped to `ProviderReauthRequiredException` (`ITEM_LOGIN_REQUIRED`), `ProviderUnavailableException`, or `ProviderException`.

**Sync pipeline** (`SyncService.SyncConnectionAsync`), idempotent and resumable:
1. Acquire a Postgres advisory lock on the connection ID (skip if held).
2. Decrypt the credential **in memory only**, then call `SyncAsync` in a loop until `has_more = false`.
3. In one DB transaction per page: upsert accounts and balances; upsert added and modified transactions (pending → posted replacement via `pending_external_id`); delete removed transactions; save the cursor.
4. Post-process the affected date range: `Categorizer` (never overwrite `category_source = 'user'`), `TransferMatcher`, recurring match.
5. Update `last_synced_at`, `status`. On `ITEM_LOGIN_REQUIRED`, set `status = 'reauth_required'`.

**Triggers:**
- Plaid `SYNC_UPDATES_AVAILABLE` webhook: verified (`Plaid-Verification` JWT, ES256, key from `/webhook_verification_key/get`, body SHA-256 match, `iat` ≤ 5 min), then deduplicated through `webhook_events`.
- The `sync-connections` job every 6 h.
- The user's "Refresh" (rate-limited 6/h). **Paid "refresh" endpoints are never called** (RES-001 §7.3).

**Environments:** two Plaid clients are registered: `sandbox` (everyone) and `production` (requires the `RealLinking` policy). The connection's `environment` selects the client.

**Duplicate guard:** before creating a link token, reject with `409 duplicate_connection` if an active connection exists for the same `(provider, environment, institution_id)`. Re-auth always uses Plaid Link **update mode** on the existing Item.

---

## 6. API Surface

Full schemas are in CON-002. Route groups:

| Group | Base | Auth policy | Notes |
|:------|:-----|:------------|:------|
| Auth | `/api/auth/*` | Anonymous (except `me`, `logout`, MFA management) | CON-001 §2 |
| Profile & security | `/api/me`, `/api/me/mfa/*`, `/api/me/sessions`, `/api/me/export`, `DELETE /api/me` | Authenticated, `NotDemo` for destructive operations | |
| Connections | `/api/connections` | Authenticated; `RealLinking` for `environment=production` | Link token, exchange, sync, reconnect, disconnect |
| Accounts | `/api/accounts` | Authenticated | List, detail, update flags, manual accounts (V2) |
| Net worth | `/api/net-worth`, `/api/net-worth/history` | Authenticated | |
| Transactions | `/api/transactions` | Authenticated | Keyset pagination, filters, recategorize (+ "create rule"), notes, exclude |
| Categories & rules | `/api/categories`, `/api/rules` | Authenticated | |
| Recurring | `/api/recurring` | Authenticated | Confirm, dismiss, manual add, upcoming 30 days |
| Budget | `/api/budget/profile`, `/api/budget/styles`, `/api/budget/months/{yyyy-MM}`, `/api/budget/wizard/*`, `/api/budget/safe-to-spend` | Authenticated | BLU-005 |
| Goals & limits | `/api/goals`, `/api/sinking-funds`, `/api/spending-limits` | Authenticated | |
| Reports | `/api/reports/spending-by-category`, `/month-over-month`, `/year-over-year`, `/income-vs-expense`, `/fifty-thirty-twenty` | Authenticated | Server-computed series |
| Dashboard | `/api/dashboard` | Authenticated | One aggregate call for the landing page |
| Webhooks | `/api/webhooks/plaid` | Anonymous + signature | No antiforgery |
| Admin | `/api/admin/users/{id}/real-linking`, `/api/admin/jobs` | `Admin` | |
| Health | `/health/live`, `/health/ready` | Anonymous | `ready` checks DB |

Response conventions and status codes: CON-001 §3.2 (this document defers to it).

---

## 7. Authentication & Authorization

| Decision | Value |
|:---------|:------|
| Scheme | Identity application cookie (CON-001 §2.1) |
| MFA | TOTP + 10 recovery codes; required for the `RealLinking` policy |
| Lockout | Progressive 15 m / 30 m / 1 h / 24 h after 5 failures (CON-001 §2.4) |
| External OAuth (Google, etc.) | Not in MVP |
| Roles | `admin` only. Everything else is ownership-scoped |

| Policy | Requirement |
|:-------|:------------|
| *(fallback)* | Authenticated user |
| `NotDemo` | `is_demo = false` (demo cannot delete itself, change email, or link production) |
| `RealLinking` | `two_factor_enabled = true` AND `real_linking_enabled = true` AND email confirmed |
| `Admin` | Role `admin` |

---

## 8. Background Jobs (`Headroom.Jobs`)

Each job is an Application service method invoked by name (GOV-008 §8). Each run:
- records `job_runs`
- takes a global advisory lock per job name
- processes users in batches of 50 with per-user error isolation (one user's failure is logged, not fatal)
- exits non-zero only on infrastructure failure

| Job | Notes |
|:----|:------|
| `sync-connections` | Active connections older than 6 h since `last_synced_at` |
| `snapshot-balances` | One row per account per user-local date; upsert |
| `close-months` | For users whose local month has ended: compute `carry_in` for next month (BLU-005 §3), set `closed` |
| `detect-recurring` | Creates `suggested` items only; never auto-confirms |
| `reset-demo` | Deterministic re-seed (BLU-002-SD §4) |
| `purge-retention` | `audit_events` > 1 y, `webhook_events` > 30 d, `job_runs` > 90 d, `idempotency_keys` > 24 h (EVO-002) |
| `grant-admin <email>` | One-time CLI; audited |

---

## 9. Testing Strategy

| Layer | Type | Tools | Must cover |
|:------|:-----|:------|:-----------|
| Domain engines | Unit + **property-based** | xUnit, FsCheck, Shouldly | BLU-005 §6 worked example (exact numbers); §7 edge cases; invariants such as "STS + flexible spent + committed = income + carry-in", "rollover none never carries", "sized limits ≤ room" |
| Application | Integration | Testcontainers PostgreSQL, fake `IAccountProvider` with scripted pages, `FakeTimeProvider` | Sync idempotency (replay the same page twice → no duplicates), pending→posted, removed tx, user category never overwritten, month close |
| Api | End-to-end HTTP | `WebApplicationFactory` + Testcontainers | Auth flows; **lockout progression 15/30/60/1440**; reset clears lockout; IP from trusted proxy only; **cross-user access returns 404** on every route (generated test over the route table); CSRF required; Problem Details shape; security headers |
| Architecture | Static | NetArchTest | Domain references nothing; Api does not reference EF types in controllers; `IgnoreQueryFilters` allowlist |
| Contract | Snapshot | Committed `openapi.json` diff | Drift fails CI |
| Provider (optional, nightly) | Live sandbox | Plaid Sandbox credentials from CI secrets | Link → sync → remove round trip |

**Coverage gates (CI):** Domain ≥ 95% line and branch; overall ≥ 80%.

---

## 10. Configuration & Secrets

Options are bound with `IOptions<T>` and validated on start (`ValidateDataAnnotations().ValidateOnStart()`).

| Key (env var form) | Example | Req | Source (prod) |
|:-------------------|:--------|:----|:--------------|
| `ConnectionStrings__Headroom` | `Host=…;Database=headroom;Ssl Mode=Require` | ✅ | Key Vault |
| `Plaid__Sandbox__ClientId` / `__Secret` | — | ✅ from SPR-003 (EVO-004) | Key Vault |
| `Plaid__Production__ClientId` / `__Secret` | — | ⬜ (only when real linking is enabled) | Key Vault |
| `Plaid__WebhookUrl` | `https://<host>/api/webhooks/plaid` | ✅ | App setting |
| `Crypto__KeyVaultKeyId` | `https://<vault>.vault.azure.net/keys/hr-kek` | ✅ prod | App setting (Managed Identity auth) |
| `Crypto__LocalDevKek` | base64 256-bit | dev only | `dotnet user-secrets` |
| `Email__Provider` | `acs` \| `smtp` | ✅ | App setting |
| `Email__AcsConnectionString` | — | prod | Key Vault |
| `Email__From` | `no-reply@<domain>` | ✅ | App setting |
| `Security__TrustedProxyNetworks` | `100.100.0.0/16` (ingress range; confirm) | ✅ prod | App setting |
| `App__PublicBaseUrl` | `https://<host>` | ✅ | Used in emails |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | — | prod | App setting |

**Rules:**
- No secrets in `appsettings*.json` or git.
- Production uses **Managed Identity** for Key Vault (no client secrets).
- Startup fails fast if a required option is missing.

---

## 11. Compliance Checklist

- [x] Design decisions with rationale
- [x] Architecture diagram
- [x] Project structure
- [x] Layer contracts with code examples
- [x] Route groups (full map in CON-002)
- [x] Response conventions deferred to CON-001
- [x] Auth strategy and policies
- [x] Testing strategy covers all layers
- [x] Configuration enumerated
- [x] Human approval of GOV-008 amendments A-1..A-3 (2026-12-09)
- [x] Dependency allowlist (§12, EVO-002 approved 2026-12-09)

---

## 12. Dependency Allowlist (EVO-002, GOV-003 §17)

Packages not listed here require an EVO. Versions are pinned in `Directory.Packages.props`.

**Companions (EVO-004):** official companions and required peers of listed packages are pre-approved. Ratified: `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.ApiDescription.Server`, `dotnet-ef` (local tool), `Testcontainers`, and `FsCheck.Xunit.v3` (in place of `FsCheck.Xunit`).

**Prerelease exception:** `OpenTelemetry.Instrumentation.EntityFrameworkCore` is pinned to a prerelease until a stable release exists.

| Area | Packages |
|:-----|:---------|
| Persistence | `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions`, `Microsoft.EntityFrameworkCore.Design` (tooling) |
| Identity & keys | `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` |
| API & validation | `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore` (Development only), `FluentValidation` (+ `FluentValidation.DependencyInjectionExtensions`) |
| Providers & Azure | `Going.Plaid`, `Azure.Identity`, `Azure.Security.KeyVault.Keys`, `Azure.Communication.Email` |
| Email (dev) | `MailKit` (SMTP to Mailpit; `System.Net.Mail.SmtpClient` is not recommended by Microsoft) |
| Resilience & observability | `Microsoft.Extensions.Http.Resilience`, `Serilog.AspNetCore`, `Serilog.Formatting.Compact`, `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `OpenTelemetry.Instrumentation.EntityFrameworkCore`, `Azure.Monitor.OpenTelemetry.Exporter` |
| Mapping & analyzers | `Riok.Mapperly`, `Microsoft.CodeAnalysis.BannedApiAnalyzers`, `SonarAnalyzer.CSharp` |
| Tests | `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Shouldly`, `FsCheck.Xunit`, `Testcontainers.PostgreSql`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`, `NetArchTest.Rules`, `coverlet.collector` |

---

> *"Domain decides. Application orchestrates. Infrastructure talks to the world. Api only translates."*
