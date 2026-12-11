---
id: SPR-001-BE
title: "Foundation — Solution, Database, Pipeline, CI"
type: how-to
status: CLOSED
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, backend]
related: [BCK-001, AGT-002-BE, BLU-002, BLU-002-SD, BLU-003, CON-001, CON-002, GOV-008]
created: 2026-12-09
updated: 2026-12-10
version: 1.0.0
---

> **BLUF:** Sprint SPR-001-BE stands up the backend skeleton: solution layout, local environment, the complete BLU-002 schema, reference seed, the HTTP pipeline (errors, headers, rate limits, health), observability, OpenAPI, the jobs host, and CI. 9 tasks (T-001…T-009) for the Backend Developer (AGT-002-BE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-001-BE: Foundation — Solution, Database, Pipeline, CI

**Phase:** 1 — Foundation
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Backend Developer (AGT-002-BE)
**Dependencies:** None (first sprint). Needs A-010/A-011 (repo exists)
**Contracts:** CON-001 §1, §3, §5, §6, §8 · CON-002 §14
**Sprint branch:** `feature/SPR-001-BE-foundation`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | XML doc comments on all public types/members; `backend/README.md` updated for any new setup step |
| **GOV-002** | AGT-002-BE §7 test matrix for every new file; coverage gates Domain ≥ 95% line+branch, overall ≥ 80%; cross-user 404 test per new route. **Sprint focus:** Testcontainers Postgres in CI from day one; architecture tests; schema snapshot test vs BLU-002 |
| **GOV-003** | v3.0.0 §9 (C#) + §15–§19; PR completes the §20 checklist; Mapperly only; `TimeProvider` only. **Sprint focus:** Analyzer + BannedSymbols baseline established here (GOV-003 §9, §17). Everything later inherits it |
| **GOV-004** | All errors as RFC 9457 via the global handler with CON-001 §3.2 / CON-002 codes; no try/catch in controllers |
| **GOV-005** | Branch `feature/SPR-001-BE-foundation`. Commits `feat(SPR-001-BE): T-XXX …`. One PR per sprint + early contract-stub PR (EVO-002 item 3) |
| **GOV-006** | Serilog structured templates with `TraceId`/`UserId` (GUID); never secrets, tokens, passwords, or full account numbers |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; contract gaps → `EVO-` |
| **GOV-008** | Secrets only via user-secrets (dev) / Key Vault (prod); jobs are CLI commands, never in-process timers |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0` |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Backend Developer Tasks

### T-001: Solution scaffolding
- **Backlog:** B-001
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** None
- **Contracts:** —
- **Blueprints:** BLU-003 §3; GOV-003 §9, §17
- **Deliverable:**
  - `backend/Headroom.sln` with 5 src + 4 test projects and references exactly per BLU-003 §3
  - `Directory.Build.props`: `net10.0`, `Nullable`, `TreatWarningsAsErrors`, `AnalysisLevel=latest-recommended`, SonarAnalyzer, BannedApiAnalyzers
  - `Directory.Packages.props` (central package management, exact pins) + `packages.lock.json` (locked restore)
  - `BannedSymbols.txt` with every GOV-003 banned API; `.editorconfig`
- **Acceptance criteria:**
  - `dotnet build -warnaserror` passes from a clean clone
  - Using `DateTime.UtcNow` anywhere in `src/` fails the build (demonstrated once, then reverted)
  - Only BLU-003 §12 allowlisted packages referenced (EVO-002 item 2)
- **Status:** [x] Done

### T-002: Local environment
- **Backlog:** B-002
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** T-001
- **Contracts:** CON-001 §1
- **Blueprints:** GOV-008 §3, §9; BLU-003 §10
- **Deliverable:**
  - Root `docker-compose.yml`: `postgres:16` (healthcheck, named volume) and `axllent/mailpit` (1025/8025)
  - User-secrets setup; `appsettings.Development.json` with **no secrets**
  - Options classes bound with `ValidateDataAnnotations().ValidateOnStart()` for every BLU-003 §10 key
  - `backend/README.md` quick start (compose up, user-secrets, run, test)
- **Acceptance criteria:**
  - `docker compose up -d` → both services healthy
  - API boots on `:5080` with only user-secrets configured
  - Missing `ConnectionStrings:Headroom` → startup fails with a clear message naming the key (test)
- **Status:** [x] Done

### T-003: Persistence and full schema
- **Backlog:** B-003
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** T-001, T-002
- **Contracts:** CON-001 §8
- **Blueprints:** BLU-002 (all); BLU-003 §4.4; EVO-002 item 1
- **Deliverable:**
  - `AppDbContext` + `IAppDbContext`; one `IEntityTypeConfiguration` per table; snake_case naming
  - UUID v7 value generation; `NUMERIC(14,2)` money; TEXT + CHECK enums; all unique/partial indexes
  - Global `user_id` query filters via `ICurrentUser`
  - Initial migration covering **every** BLU-002 table (Identity included) + `idempotency_keys` (EVO-002)
  - EF migration bundle buildable for CD (A-022)
- **Acceptance criteria:**
  - Migration applies cleanly to an empty Postgres (Testcontainers)
  - Schema snapshot test (information_schema tables/columns/types/indexes/checks) matches BLU-002
  - Isolation test: for **every** user-owned entity, user A's context cannot read user B's rows
  - `IgnoreQueryFilters()` appears only in allowlisted files (architecture test)
- **Status:** [x] Done

### T-004: Reference seed
- **Backlog:** B-004
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** T-003
- **Contracts:** —
- **Blueprints:** BLU-002-SD §1–§3
- **Deliverable:**
  - Budget styles (6; Custom = NULL style), category templates (47 = 14 groups / 33 leaves), 39 Plaid PFC mappings, `admin` role
  - Seeding mechanism per BLU-002-SD (idempotent)
- **Acceptance criteria:**
  - BLU-002-SD verification query returns the documented counts
  - Running the seed twice changes nothing (test)
- **Status:** [x] Done

### T-005: HTTP pipeline
- **Backlog:** B-005
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** T-002
- **Contracts:** CON-001 §3, §5, §6; CON-002 §14
- **Blueprints:** BLU-003 §4.1; GOV-004
- **Deliverable:**
  - Global exception handler → RFC 9457 with `code` and `traceId`; 422 `errors` shape; custom exception → status/code map
  - Security headers + CSP exactly per CON-001 §5 (on success **and** error responses)
  - Rate limiter policies per CON-001 §6 (auth 10/min/IP, demo 10/min, sync 6/h/user, standard 120/min) → 429 Problem + `Retry-After`
  - `ForwardedHeaders` trusting only `Security:TrustedProxyNetworks`
  - `/health/live` and `/health/ready` (DB check)
- **Acceptance criteria:**
  - Unhandled exception → 500 Problem with no stack trace or exception text
  - Header test runs over a 200, a 404, a 422, and a 500
  - `/health/ready` → 503 when the DB is down
  - Spoofed `X-Forwarded-For` from an untrusted IP is ignored
- **Status:** [x] Done

### T-006: Observability
- **Backlog:** B-006
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** T-005
- **Contracts:** —
- **Blueprints:** GOV-006; BLU-003 §10
- **Deliverable:**
  - Serilog compact JSON + request logging; W3C trace context; `traceId` in Problem Details equals log `TraceId`
  - OpenTelemetry traces/metrics (ASP.NET Core, HttpClient, EF Core); Azure Monitor exporter only when the connection string is set
  - Destructuring/redaction policy for `Password`, `Token`, `Secret`, `AccessToken`, `AccountNumber`, `Authorization`, cookies
- **Acceptance criteria:**
  - Log-capture test: an object with sensitive properties is logged redacted
  - Request log line contains method, route template, status, elapsed, `TraceId`, no query string values
- **Status:** [x] Done

### T-007: OpenAPI and SPA hosting
- **Backlog:** B-007
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** T-005
- **Contracts:** CON-001 §1, §8
- **Blueprints:** BLU-003 §3, §6; GOV-008 §6
- **Deliverable:**
  - `Microsoft.AspNetCore.OpenApi` document: camelCase, enums as strings, nullable-always-present, Problem Details schemas
  - Build target writes `backend/openapi.json`; committed; drift test fails CI
  - Scalar UI in Development only
  - Static files from `wwwroot` + `MapFallbackToFile("index.html")` for non-`/api`, non-`/health` paths
- **Acceptance criteria:**
  - `GET /accounts/123` (client route) → `index.html`; `GET /api/nope` → 404 Problem JSON, never HTML
  - Changing a DTO without regenerating `openapi.json` fails the drift test
- **Status:** [x] Done

### T-008: Jobs host
- **Backlog:** B-008
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** T-003, T-006
- **Contracts:** —
- **Blueprints:** BLU-003 §8; GOV-008 §8
- **Deliverable:**
  - `Headroom.Jobs` console: `dotnet Headroom.Jobs.dll <job-name>`; job registry; `noop` job for verification
  - `job_runs` recording (start, finish, status, counts, error summary)
  - Global Postgres advisory lock per job name; batch-of-50 per-user loop with error isolation
  - Exit codes: 0 success/skipped, 1 infrastructure failure, 2 usage
- **Acceptance criteria:**
  - Unknown job → exit 2 with usage text
  - Two concurrent runs of the same job → one runs, the other records `skipped` and exits 0
  - A throwing user in a batch is logged and counted; the run still succeeds
- **Status:** [x] Done

### T-009: Architecture tests, Docker, CI
- **Backlog:** B-009
- **Branch:** `feature/SPR-001-BE-foundation`
- **Dependencies:** T-001…T-008
- **Contracts:** —
- **Blueprints:** BLU-003 §3, §9; GOV-003 §17, §20
- **Deliverable:**
  - NetArchTest rules: Domain references nothing; Application ↛ Infrastructure/Api; controllers ↛ EF types; `IgnoreQueryFilters` allowlist
  - Root multi-stage `Dockerfile` (Node build of `frontend/` → `wwwroot`; publish Api + Jobs; `aspnet:10.0`, non-root)
  - `.github/workflows/backend.yml`: locked restore, build `-warnaserror`, `dotnet format --verify-no-changes`, tests (Testcontainers), coverlet coverage with gates (Domain ≥ 95% line+branch, overall ≥ 80%), `openapi.json` drift
- **Acceptance criteria:**
  - CI green on the sprint PR; deliberately breaking a layer rule fails CI
  - `docker build` succeeds; container serves `/health/live` 200 and `index.html` (with the FE build present)
- **Status:** [x] Done

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-001 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |
| T-002 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |
| T-003 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |
| T-004 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |
| T-005 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |
| T-006 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |
| T-007 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |
| T-008 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |
| T-009 | BE | [x] | `feature/SPR-001-BE-foundation` | [ ] |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| 1 | EVO-002 approval (idempotency table, allowlist, PR rule, carry recalculation) | Architect | EVO-002 | Resolved 2026-12-09 |
| 2 | T-009: `index.html` served from the FE build is **deferred to A-019 (Architect integration)**. `frontend/` is not on this branch; the .NET stages were verified with an uncommitted stub `wwwroot/index.html` (`/health/live` 200, client route → stub shell, `/api/nope` → Problem JSON, non-root user). CI does not run `docker build` until `frontend/` exists | AGT-002-BE | — | Open |
| 3 | Question (BLU-002 §3.18 vs T-008): the `job_runs.status` CHECK has no `skipped`. A skipped run is recorded as `succeeded` with `detail.outcome = "skipped"`. Add `skipped` to the CHECK? | AGT-002-BE | — | Open |
| 4 | Question (BLU-003 §10): `Plaid:Sandbox:*` is marked required, but no keys exist this sprint. Implemented as optional until SPR-003 (only `Plaid:WebhookUrl` is required). Confirm | AGT-002-BE | — | Open |
| 5 | Question (BLU-002 §4 "no speculative indexes"): EF's automatic FK indexes are disabled, so these FK columns have no leading index: budget_profiles.budget_style_id, categories.parent_id, categorization_rules.account_id/category_id, category_budgets.category_id/user_id, category_templates.parent_code, goal_contributions.transaction_id/user_id, provider_category_map.template_code, recurring_items.account_id/category_id, savings_goals.linked_account_id, sinking_funds.user_id, spending_limits.category_id/user_id, transactions.category_id (partly covered by ix_tx_user_category_date)/recurring_item_id. Parent deletes (ON DELETE CASCADE/SET NULL) scan these tables. Add indexes? | AGT-002-BE | — | Open |
| 6 | Question (BLU-002 §3.7): in `ux_categories_name (user_id, parent_id, lower(name))`, group rows have parent_id NULL, so NULLs are distinct and group names are not unique per user. Literal DDL kept; consider `NULLS NOT DISTINCT` (PG 15+) | AGT-002-BE | — | Open |
| 7 | Question (BLU-002 §3.18): webhook_events columns have no NULL markers. Implemented as NOT NULL except `processed_at`, with no defaults and no provider CHECK. Confirm | AGT-002-BE | — | Open |
| 8 | Question (BLU-002 §3.3): "manual_monthly_income required when income_mode = manual" is implemented as CHECK `ck_budget_profiles_manual_income_required`. Confirm | AGT-002-BE | — | Open |
| 9 | Note (BLU-003 §3): Identity `User`/`Role` live in Infrastructure (`Persistence/Identity`) because Domain must not reference Identity. The Identity schema v3 passkeys table is not created (not in BLU-002) | AGT-002-BE | — | Open |
| 10 | Note (BLU-002 §1.1 says EF Core 9): EF Core 10 / Npgsql 10 is used per BLU-003 §12 (.NET 10). The OTel EF Core instrumentation is prerelease only (1.21.0-beta.2) | AGT-002-BE | — | Open |
| 11 | Note (BLU-003 §12): FsCheck.Xunit targets xunit v2; with xunit.v3 the package is FsCheck.Xunit.v3. FsCheck is unused this sprint; decide before SPR-005 | AGT-002-BE | — | Open |
| 12 | Note (GOV-006): logs carry `TraceId` = W3C traceparent (as in the CON-001 example) via LogContext. GOV-006 also mentions CorrelationId; none is added | AGT-002-BE | — | Open |
| 13 | Note: `.github/dependabot.yml` nuget/docker entries are left to the Architect (the file says they are added at the end of SPR-001) | AGT-002-BE | — | Open |
| 14 | Fix found by tests (T-005), please review: ForwardedHeadersMiddleware trusts **every** peer when KnownIPNetworks and KnownProxies are both empty; forwarded headers are now disabled unless `Security:TrustedProxyNetworks` is set. In addition, `MapControllers().RequireRateLimiting()` overrode `[EnableRateLimiting]`, so a convention now applies `standard` only to actions without a policy | AGT-002-BE | — | Open |

---

## Sprint Completion Criteria

- [ ] All tasks pass acceptance criteria
- [ ] All GOV compliance checks pass (Architect audit)
- [x] All checks pass: `dotnet build backend/Headroom.sln -warnaserror && dotnet test backend/Headroom.sln && dotnet format backend/Headroom.sln --verify-no-changes`
- [ ] CI green on the sprint PR
- [ ] `backend/openapi.json` regenerated and matches CON-002 for this sprint's routes
- [ ] Architect audit complete (VER-001 checklist)
- [ ] No open `DEF-` reports against this sprint

---

## Audit Notes (Architect)

**Audit date:** 2026-12-10   **PR:** #2   **Commit:** 18dd3e3
**Sections:** P ✅  C ✅  Q ✅  T ✅  E/L/I ✅  U N/A  A ⏳ (A-019: full image with the FE build, after both PRs merge)

**Evidence reviewed**
- CI green (`build-test`, `conventional-title`). 95 tests; line coverage 92.9% overall.
- **Domain gate:** passes trivially; Domain has no logic yet.
- **Migrations:** Up/Down/Up round trip.
- **Isolation:** tests over all 16 user-owned entities.
- **Seed:** counts match BLU-002-SD §5.
- **Pipeline tests:** headers on 200/404/422/500, 503 readiness, spoofed XFF ignored, 429 + `Retry-After`, log redaction, `traceId` correlation.
- **Jobs and architecture:** jobs exit codes and lock-skip; architecture rules proven by a deliberate violation.

**SECURITY-CRITICAL code reviewed (Architect)**
- **`AppDbContext.ApplyUserScopeFilters`:** per-instance filter over every `IUserOwned` entity + `audit_events`. It fails closed (no current user → no rows). The model-cached, per-context evaluation is proven by the A-vs-B isolation tests.
- **`HttpCurrentUser`:** reads only the authenticated principal's `NameIdentifier`.
- **`JobUserContext`:** single-user scope per job unit. This avoids `IgnoreQueryFilters` in jobs (the allowlist is empty).
- **`ApiHost.ConfigureForwardedHeaders`:** fails closed. Forwarded headers are off unless `Security:TrustedProxyNetworks` is set; loopback default cleared. Runs first in the pipeline, before the rate limiter, so per-IP limits use the real client IP.
- **Development CORS policy:** matches CON-001 §4 exactly (Development only, `localhost:5173`, listed headers and methods).

**Findings**
- **Good catches by the developer:** the ASP.NET forwarded-headers trust-all default, and `RequireRateLimiting` overriding per-action policies. Both are fixed with tests.
- **Blockers 2–14 → EVO-004** (Human decision): `job_runs 'skipped'`, companion packages + OTel EF prerelease, Plaid options timing, category name `NULLS NOT DISTINCT`, EF Core version text. FK indexes are deferred to SPR-008-BE hardening.
- **Housekeeping for the Architect:** Dependabot NuGet/npm/Docker entries; Docker image build in CI after the FE merge (A-019).
- **Developer note:** a local-only dev DB password was printed in the agent transcript. It was never committed. Rotating it in `.env` is optional.

**SECURITY-CRITICAL files reviewed by Human:** pending (`AppDbContext.cs`, `HttpCurrentUser.cs`, `JobUserContext.cs`, `ICurrentUser.cs`, `ApiHost.cs` forwarded headers)
**Verdict:** PASS (merge after Human review)
**Deploy approved:** N/A (no deploy target until A-022)

**Post-merge correction (2026-12-11):** the first audit missed a frontend/backend mismatch that failed CI once PR #1 merged. `openapi.json` had no health paths, and the problem schema names differed from the frontend's placeholder. Fixed in `4ae22b4` before PR #2 merged. VER-001 A-0 added so paired sprints are verified together. Follow-up for SPR-008: the health routes are declared in both `ApiHost.cs` and `OpenApiSetup.cs`.
**SECURITY-CRITICAL files:** merged by the Human 2026-12-11.

