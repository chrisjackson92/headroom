---
id: BCK-001
title: "Developer Backlog — Headroom"
type: planning
status: APPROVED
owner: architect
agents: [coder]
tags: [project-management, backlog, developer]
related: [PRJ-001, BLU-002, BLU-002-SD, BLU-003, BLU-004, BLU-005, BLU-006, CON-001, CON-002, GOV-008, EVO-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.1.0
---

> **BLUF:** This is the MVP developer backlog: 46 backend (B-) and 44 frontend (F-) items in **8 phases**. Each phase is one backend sprint and one frontend sprint run in parallel, plus an Architect sprint.
> - **Coverage:** every PRJ-001 §3 MVP feature and every CON-002 route maps to an item. The trace matrix is at the bottom.
> - **Parallel work:** frontend sprints build against MSW mocks typed from CON-002, so they don't wait on the backend. They switch to the real `openapi.json` when the paired backend sprint merges.
> - **Status:** DRAFT until the Human approves. Items that depend on EVO-002 are marked.

# Developer Backlog — Headroom

---

## Priority Legend

| Priority | Meaning |
|:---------|:--------|
| **P0** | Must have for MVP — blocking other work |
| **P1** | Must have for MVP — core feature |
| **P2** | Should have for MVP — enhances experience |
| **P3** | Nice to have — defer to post-MVP if needed |

## Phase Map

| Phase | Theme | Backend | Frontend | Architect | PRJ-001 features |
|:------|:------|:--------|:---------|:----------|:-----------------|
| 1 | Foundation | SPR-001-BE | SPR-001-FE | SPR-001-ARCH | — (platform) |
| 2 | Identity & Security | SPR-002-BE | SPR-002-FE | SPR-002-ARCH | 1 |
| 3 | Connections, Accounts & Net Worth | SPR-003-BE | SPR-003-FE | SPR-003-ARCH | 2, 4 |
| 4 | Transactions & Categorization | SPR-004-BE | SPR-004-FE | SPR-004-ARCH | 3 |
| 5 | Recurring, Goals & Limits | SPR-005-BE | SPR-005-FE | SPR-005-ARCH | 5, 7 |
| 6 | Budget Engine | SPR-006-BE | SPR-006-FE | SPR-006-ARCH | 6 |
| 7 | Demo, Reports & Dashboard | SPR-007-BE | SPR-007-FE | SPR-007-ARCH | 8, 10 |
| 8 | Admin, Hardening & Launch | SPR-008-BE | SPR-008-FE | SPR-008-ARCH | 1 (privacy), 2 (real linking) |

**Release points:**
- **v0.1.0** (after Phase 3): sandbox linking works end to end and is deployed to Azure.
- **v1.0.0** (after Phase 8): MVP.

---

## Backend Backlog

| # | Feature | Priority | PRJ-001 Ref | Sprint | Status |
|:--|:--------|:---------|:------------|:-------|:-------|
| B-001 | Solution scaffolding: 5 projects + 4 test projects, `Directory.Build.props` (warnings as errors, analyzers, banned APIs), central package management | P0 | §8 | SPR-001-BE | [ ] |
| B-002 | Local environment: `docker-compose.yml` (Postgres 16, Mailpit), user-secrets, `README` quick start | P0 | §8 | SPR-001-BE | [ ] |
| B-003 | `AppDbContext` + full BLU-002 schema as the initial migration, with `user_id` query filters and UUID v7 keys (+ `idempotency_keys` (EVO-002)) | P0 | §6 | SPR-001-BE | [ ] |
| B-004 | Reference seed (BLU-002-SD §1–§3): budget styles, category templates, Plaid PFC map, admin role | P0 | §5.3 | SPR-001-BE | [ ] |
| B-005 | API pipeline: RFC 9457 Problem Details + error codes, security headers/CSP, rate limiter, ForwardedHeaders, health endpoints | P0 | §6 | SPR-001-BE | [ ] |
| B-006 | Observability: Serilog JSON, OpenTelemetry, correlation IDs, redaction | P0 | §6 | SPR-001-BE | [ ] |
| B-007 | OpenAPI document generation + committed `openapi.json` + drift test; SPA static hosting with fallback | P0 | §8 | SPR-001-BE | [ ] |
| B-008 | `Headroom.Jobs` host: job dispatcher, `job_runs`, advisory locks | P0 | §6 | SPR-001-BE | [ ] |
| B-009 | Architecture tests (NetArchTest) + backend CI workflow with coverage gates | P0 | §6 | SPR-001-BE | [ ] |
| B-010 | Identity: user entity, cookie, antiforgery, `ICurrentUser`, authorization policies (`user`, `notDemo`, `realLinking`, `admin`) | P0 | §5.1 | SPR-002-BE | [ ] |
| B-011 | Email: `IEmailSender` (MailKit → Mailpit dev; ACS prod) + templates | P0 | §5.1 | SPR-002-BE | [ ] |
| B-012 | Register, confirm email, resend confirmation, HIBP password check | P0 | §5.1 | SPR-002-BE | [ ] |
| B-013 | Login + logout + `GET /auth/me`; progressive lockout 15m/30m/1h/24h + lockout email; per-IP auth rate limit | P0 | §5.1 | SPR-002-BE | [ ] |
| B-014 | Forgot/reset password (reset clears lockout) | P0 | §5.1 | SPR-002-BE | [ ] |
| B-015 | TOTP MFA: setup, enable, MFA login step, recovery codes, disable | P0 | §5.1 | SPR-002-BE | [ ] |
| B-016 | Audit events for every auth attempt (raw IP from trusted proxies) + `GET /me/security-events` | P0 | §5.1 | SPR-002-BE | [ ] |
| B-017 | Profile & sessions: `PATCH /me`, change password, revoke all sessions | P1 | §5.1 | SPR-002-BE | [ ] |
| B-018 | Envelope encryption: `EnvelopeEncryptor`, `IKeyWrapper` (local KEK dev, Key Vault prod), key versioning | P0 | §5.2 | SPR-003-BE | [ ] |
| B-019 | `IAccountProvider` + Plaid Sandbox adapter (link token, exchange, sign flip, duplicate-Item guard) | P0 | §5.2 | SPR-003-BE | [ ] |
| B-020 | Connections API (§3) including idempotent exchange (EVO-002) | P0 | §5.2 | SPR-003-BE | [ ] |
| B-021 | Sync pipeline: cursor-based transactions sync, balances, pending→posted, removed, per-connection advisory lock | P0 | §5.2 | SPR-003-BE | [ ] |
| B-022 | Plaid webhooks: JWT verification, `webhook_events`, async idempotent processing | P0 | §5.2 | SPR-003-BE | [ ] |
| B-023 | Accounts + net worth API (§4); `snapshot-balances` + `sync-connections` jobs | P1 | §5.4 | SPR-003-BE | [ ] |
| B-024 | Account deletion `DELETE /me` (revoke at providers, cascade delete) | P0 | §5.1 | SPR-003-BE | [ ] |
| B-025 | Transactions API (§5): keyset paging, filters, update, bulk categorize | P0 | §5.3 | SPR-004-BE | [ ] |
| B-026 | Categorizer engine (precedence: user > rule > provider map > uncategorized) + MerchantNormalizer, wired into sync | P0 | §5.3 | SPR-004-BE | [ ] |
| B-027 | Categories API (§6): 2-level CRUD, `category_in_use`; user category set copied from templates on first login | P0 | §5.3 | SPR-004-BE | [ ] |
| B-028 | Rules API (§6): CRUD, ordering, apply-to-history | P1 | §5.3 | SPR-004-BE | [ ] |
| B-029 | TransferMatcher (exclude internal transfers from spending) | P1 | §5.3 | SPR-004-BE | [ ] |
| B-030 | CSV export `GET /transactions/export` (formula-injection safe) | P2 | §5.3 | SPR-004-BE | [ ] |
| B-031 | RecurringDetector + CadenceClassifier engines; `detect-recurring` job | P1 | §5.5 | SPR-005-BE | [ ] |
| B-032 | Recurring API (§7) incl. upcoming | P1 | §5.5 | SPR-005-BE | [ ] |
| B-033 | Savings goals + contributions API (§9) | P1 | §5.7 | SPR-005-BE | [ ] |
| B-034 | Sinking funds API (§9; creates `sinking` category) | P1 | §5.7 | SPR-005-BE | [ ] |
| B-035 | Spending limits API (§9) with current-period progress | P1 | §5.7 | SPR-005-BE | [ ] |
| B-036 | Budget engines: SafeToSpend, Rollover, StyleSizer, Lens (FsCheck property tests; BLU-005 §6 worked example exact) | P1 | §5.6 | SPR-006-BE | [ ] |
| B-037 | Budget profile, styles, months, lines, income override, copy-previous, STS API (§8) | P1 | §5.6 | SPR-006-BE | [ ] |
| B-038 | Starter wizard API: proposal, suggest-style, apply | P1 | §5.6 | SPR-006-BE | [ ] |
| B-039 | `close-months` job with carry-chain recalculation (EVO-002 item 4) | P1 | §5.6 | SPR-006-BE | [ ] |
| B-040 | Deterministic demo seeder (BLU-002-SD §4, 24 months) + `POST /auth/demo` + `reset-demo` job + `demo_restricted` enforcement | P1 | §3 #10 | SPR-007-BE | [ ] |
| B-041 | Reports API (§10): spending by category, MoM, YoY, income vs. expense, 50/30/20 | P1 | §5.8 | SPR-007-BE | [ ] |
| B-042 | Dashboard API (§11), p95 < 300 ms | P1 | §5.8 | SPR-007-BE | [ ] |
| B-043 | Admin API (§13) + `grant-admin` CLI | P1 | §5.2 | SPR-008-BE | [ ] |
| B-044 | `purge-retention` job | P1 | §6 | SPR-008-BE | [ ] |
| B-045 | Plaid production configuration path (Plan A) behind `realLinking`; MFA required | P1 | §5.2 | SPR-008-BE | [ ] |
| B-046 | Hardening: performance pass (indexes, N+1), security review fixes, cross-user isolation test over all routes | P0 | §6 | SPR-008-BE | [ ] |

---

## Frontend Backlog

| # | Feature | Priority | PRJ-001 Ref | Sprint | Status |
|:--|:--------|:---------|:------------|:-------|:-------|
| F-001 | Vite 7 + React 19 + TS strict scaffold, ESLint flat + Prettier, path aliases, scripts | P0 | §8 | SPR-001-FE | [ ] |
| F-002 | Tailwind v4 + shadcn/ui init + design tokens (light/dark selected values, BLU-004 §7.1) + theme provider | P0 | §6 | SPR-001-FE | [ ] |
| F-003 | API pipeline: `gen:api`, `client.ts` (CSRF + 401 middleware), `problem.ts`, `query-keys.ts`, QueryClient | P0 | §8 | SPR-001-FE | [ ] |
| F-004 | Router with all BLU-004 §6.1 routes (lazy placeholders), PublicLayout, AppShell (sidebar + mobile tab bar), skip link, focus management | P0 | §6 | SPR-001-FE | [ ] |
| F-005 | Shared libs: `money.ts`, `dates.ts` (local calendar parsing), `MoneyText`, `DataBoundary` (4 states), `PageHeader` | P0 | §6 | SPR-001-FE | [ ] |
| F-006 | Test harness: Vitest + RTL + typed MSW handlers; Playwright + axe skeleton | P0 | §6 | SPR-001-FE | [ ] |
| F-007 | Storybook + a11y add-on; Impeccable (pinned, telemetry off, `design:sync`, detector report-only) | P0 | §6 | SPR-001-FE | [ ] |
| F-008 | Frontend CI: lint, typecheck, test, build, `gen:api` drift, Storybook test, banned-script check | P0 | §6 | SPR-001-FE | [ ] |
| F-009 | Chart kit (`components/charts`): ChartFrame + table view, HeroFigure, StatTile, Meter/MeterList, RankedBars, StackedColumns, GroupedColumns, TrendLine/Area, legend, keyboard nav | P0 | §5.8 | SPR-003-FE | [ ] |
| F-010 | Auth session: `AuthProvider` (`/auth/me`), `RequireAuth`, `RequireAdmin`, `hr:unauthenticated` handling, returnTo | P0 | §5.1 | SPR-002-FE | [ ] |
| F-011 | Register, confirm-email, resend confirmation | P0 | §5.1 | SPR-002-FE | [ ] |
| F-012 | Login + MFA step (code or recovery code); lockout and rate-limit messages | P0 | §5.1 | SPR-002-FE | [ ] |
| F-013 | Forgot / reset password | P0 | §5.1 | SPR-002-FE | [ ] |
| F-014 | Settings › Profile (display name, time zone) | P1 | §5.1 | SPR-002-FE | [ ] |
| F-015 | Settings › Security: change password, MFA enroll (QR via `qrcode.react` (EVO-002)) / disable / recovery codes, revoke sessions, security events | P0 | §5.1 | SPR-002-FE | [ ] |
| F-016 | Idle-timeout handling (30 min) + session-expired UX | P1 | §5.1 | SPR-002-FE | [ ] |
| F-017 | Landing page (public) + Privacy page (incl. IP logging disclosure) | P1 | §5.1 | SPR-002-FE | [ ] |
| F-018 | Settings › Connections: list, `PlaidLinkButton` (link + update mode), sync now, disconnect (keep history default), duplicate-Item message | P0 | §5.2 | SPR-003-FE | [ ] |
| F-019 | Sync status in TopBar (last synced, syncing, needs reauth → Reconnect) | P1 | §5.2 | SPR-003-FE | [ ] |
| F-020 | Accounts page: grouped by type, net worth summary, hide/rename/include toggles | P1 | §5.4 | SPR-003-FE | [ ] |
| F-021 | Net worth history chart (area ↔ assets/liabilities lines) with range filter | P1 | §5.4 | SPR-003-FE | [ ] |
| F-022 | Delete account flow (Settings › Security, password + MFA confirm) | P0 | §5.1 | SPR-003-FE | [ ] |
| F-023 | Transactions page: virtualized list (EVO-002), URL filters as chips, keyset "load more", pending marker | P0 | §5.3 | SPR-004-FE | [ ] |
| F-024 | Transaction detail/edit: recategorize with Undo toast, notes, hide; "create rule from this" | P0 | §5.3 | SPR-004-FE | [ ] |
| F-025 | Bulk categorize (selection + keyboard) | P1 | §5.3 | SPR-004-FE | [ ] |
| F-026 | `CategoryPicker` (recent-for-merchant first) | P0 | §5.3 | SPR-004-FE | [ ] |
| F-027 | Account register `/accounts/:id` (transactions for one account) | P1 | §5.4 | SPR-004-FE | [ ] |
| F-028 | Settings › Categories (2-level, kind/bucket, archive, in-use error) | P1 | §5.3 | SPR-004-FE | [ ] |
| F-029 | Settings › Rules (CRUD, drag/keyboard reorder, apply to history) | P1 | §5.3 | SPR-004-FE | [ ] |
| F-030 | CSV export action | P2 | §5.3 | SPR-004-FE | [ ] |
| F-031 | Recurring page: suggested (confirm/dismiss), confirmed bills & income, next 30 days | P1 | §5.5 | SPR-005-FE | [ ] |
| F-032 | Goals page + goal detail: progress meter, contributions, projected date | P1 | §5.7 | SPR-005-FE | [ ] |
| F-033 | Sinking funds UI | P1 | §5.7 | SPR-005-FE | [ ] |
| F-034 | Spending limits UI (meter list with status icon + label) | P1 | §5.7 | SPR-005-FE | [ ] |
| F-035 | Budget month page: summary, STS, lens, lines by group (MeterList), edit plan, rollover modes, closed-month notice | P1 | §5.6 | SPR-006-FE | [ ] |
| F-036 | Month navigation + copy previous + income override | P1 | §5.6 | SPR-006-FE | [ ] |
| F-037 | Starter wizard `/budget/setup` (5 steps, style presets, custom %, suggest-style, back links) | P1 | §5.6 | SPR-006-FE | [ ] |
| F-038 | Demo entry ("Try the demo" on landing) + `DemoBanner` + `demo_restricted` handling | P1 | §3 #10 | SPR-007-FE | [ ] |
| F-039 | Dashboard: STS hero + meter, net worth tile, budget status, upcoming, goals, alerts | P1 | §5.8 | SPR-007-FE | [ ] |
| F-040 | Reports `/reports?tab=`: spending, trends (MoM), yoy, income, lens, each with table view | P1 | §5.8 | SPR-007-FE | [ ] |
| F-041 | Playwright visual baselines (BLU-006 §13.3) on demo seed + Lighthouse CI gates | P1 | §6 | SPR-007-FE | [ ] |
| F-042 | Admin page: users (real-linking toggle), job runs | P1 | §5.2 | SPR-008-FE | [ ] |
| F-043 | Real-linking UX: environment choice for allowlisted users, MFA-required gate | P1 | §5.2 | SPR-008-FE | [ ] |
| F-044 | Hardening: a11y sweep (WCAG 2.2 AA), perf budgets, empty/error states audit, keyboard shortcuts + `?` help | P1 | §6 | SPR-008-FE | [ ] |

---

## Traceability

| PRJ-001 §3 feature | CON-002 | Backend | Frontend |
|:-------------------|:--------|:--------|:---------|
| 1 Auth & user accounts | §1, §2 | B-010–B-017, B-024 | F-010–F-017, F-022 |
| 2 Account aggregation | §3, §12 | B-018–B-022, B-045 | F-018, F-019, F-043 |
| 3 Transactions & categorization | §5, §6 | B-025–B-030 | F-023–F-030 |
| 4 Accounts & net worth | §4 | B-023 | F-020, F-021, F-027 |
| 5 Income & recurring | §7 | B-031, B-032 | F-031 |
| 6 Budgeting tool | §8 | B-036–B-039 | F-035–F-037 |
| 7 Goals & limits | §9 | B-033–B-035 | F-032–F-034 |
| 8 Visualizations | §10, §11 | B-041, B-042 | F-009, F-039, F-040 |
| 9 Manual accounts & CSV import | — | V2 (not scheduled) | V2 |
| 10 Demo mode | §1 `demo` | B-040 | F-038 |
| Admin / ops | §13, §14 | B-005, B-008, B-043, B-044 | F-042 |

**Out of MVP (PRJ-001 §7 V2/V3):**
- Zero-based mode, forecasts, debt planner, split transactions, CSV/OFX import, manual assets, alerts.
- SimpleFIN and Schwab adapters (Plan B moves these forward only if the Plaid Trial is declined — PRJ-001 §9 #10).
- Holdings detail.

---

> *"The backlog is a priority queue. The Architect decides what runs next."*
