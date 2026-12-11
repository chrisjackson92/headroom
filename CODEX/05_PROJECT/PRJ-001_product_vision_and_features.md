# PRJ-001 — Headroom: Product Vision & Feature Roadmap

> **Status:** APPROVED (Human, 2026-12-09) — one open decision (§9 #10, Plaid Plan A/B)
> **Owner:** Human (authored from Human requirements, drafted by Architect Agent)
> **Created:** 2026-12-09
> **Last Updated:** 2026-12-09

---

> [!NOTE]
> Items marked **(proposed)** are Architect recommendations not yet confirmed by the Human. Everything else reflects stated Human requirements.

---

## 1. Product Vision

Headroom is a **personal finance app that aggregates a user's banking, credit, and brokerage accounts into one place to track spending, net worth, goals, and budgets over time**.

### Core Value Proposition

> **One honest number every day — "what can I safely spend?" — backed by a complete, automatically-synced picture of everything you own and owe.** (proposed)

### Key Differentiator

**(proposed)** A "Safe-to-Spend" budgeting engine that combines income, detected recurring bills, goal contributions, and category limits into a single forward-looking figure, rather than only reporting what already happened.

### Secondary Purpose

This is a **portfolio / resume project**. That imposes real requirements:
- A public **demo mode** with realistic seeded data so a reviewer can explore without linking real accounts.
- A clean public repository: README, architecture docs, CI, tests, and live deployment.
- Visible engineering competence in security (financial data), data modelling, and integrations.

### Inspirations

- YNAB — zero-based "give every dollar a job" discipline
- Monarch Money / Copilot — polished aggregation, net worth, and recurring detection
- Mint (discontinued) — automatic categorization and the broad "everything in one place" scope

---

## 2. Target Users

| Segment | Description | Primary Pain Point |
|:--------|:------------|:-------------------|
| Primary user (owner) | An individual with several checking, savings, credit, loan, and brokerage accounts | Money is spread across institutions; there's no single view of spending, net worth, or progress |
| Portfolio reviewer | A recruiter or hiring engineer evaluating the project | Needs to understand and try the app in under 5 minutes without real bank credentials |

---

## 3. Core Features (MVP)

| # | Feature | Description | Priority |
|:--|:--------|:------------|:---------|
| 1 | Auth & user accounts | Sign up/in, secure sessions, per-user data isolation, demo account | P0 |
| 2 | Account aggregation | Link bank, credit, loan, and brokerage accounts through an aggregator; scheduled + on-demand sync | P0 |
| 3 | Transaction ingest & categorization | Import transactions, auto-categorize, user overrides, user-defined rules ("merchant X → category Y") | P0 |
| 4 | Accounts & net worth | List accounts grouped by type (checking, savings, credit, loans, investments); assets − liabilities = net worth; daily snapshots for history | P1 |
| 5 | Income & recurring tracking | Detect income streams and recurring expenses/subscriptions; let the user confirm/edit | P1 |
| 6 | Budgeting tool | Monthly category budgets with rollover + Safe-to-Spend (see §5.6) | P1 |
| 7 | Goals | Savings goals (target amount + date, linked account or manual contributions) and spending limits, with progress | P1 |
| 8 | Visualizations | Month-over-month and year-over-year spending by category, income vs. expense, net worth trend | P1 |
| 9 | Manual accounts & CSV import | Fallback for institutions the aggregator can't reach, and for assets like a car or house | P2 (V2 — not in MVP contract) |
| 10 | Demo mode | One-click login to a seeded account with 24 months of realistic data | P1 (resume-critical) |

**Priority Legend:**
- **P0** — Blocking; nothing works without this
- **P1** — Core value; MVP is incomplete without this
- **P2** — Enhances experience; defer if timeline is tight
- **P3** — Nice to have; post-MVP

---

## 4. User Flows (Happy Path)

### 4.1 Onboarding

```
1. User signs up (or clicks "Try the demo")
2. User links first institution through the aggregator's hosted widget (Headroom never sees bank credentials)
3. Backend exchanges token, pulls accounts + up to 24 months of transactions, categorizes them
4. Dashboard shows net worth, this month's spending, detected recurring bills, and a suggested starter budget
```

### 4.2 Daily Check-in

```
1. User opens the app → dashboard shows Safe-to-Spend today/this month
2. User reviews new transactions, re-categorizes any mistakes (optionally creating a rule)
3. Budget and goal progress bars update
```

### 4.3 Monthly Review

```
1. User opens Reports → month-over-month by category, YoY comparison, income vs. expense
2. User adjusts next month's category budgets; unspent amounts roll over (if enabled)
```

---

## 5. Feature Specifications

### 5.1 Authentication & Security
- Email + password with a strong hash (Argon2id/bcrypt)
- TOTP 2FA in MVP (required for any user with a real-data connection; optional for Sandbox-only users). Moved from V2 on 2026-12-09 because of Plaid security expectations (RES-001 §7.5)
- Privacy policy page, and account deletion that removes all data and revokes provider connections (Plaid `/item/remove`)
- Per-user data isolation enforced in the data layer
- Aggregator access tokens encrypted at rest; never logged; never sent to the frontend
- Headroom never stores bank credentials (the aggregator's hosted link flow handles them)

### 5.2 Account Aggregation
- Provider-abstraction interface (`IAccountProvider`) so the aggregator can be swapped (proposed)
- Supports account types: depository (checking/savings), credit, loan, investment
- Incremental transaction sync, webhook-driven where supported, plus manual "Refresh"
- Investment holdings and balances (brokerage); position-level detail is V2
- Handles re-authentication-required errors gracefully

### 5.3 Transactions & Categorization
- Two-level category hierarchy (e.g., Food → Groceries), seeded defaults, user-editable
- Categorization precedence: user rule > user manual override history > aggregator category > "Uncategorized"
- Transfers between own accounts detected and excluded from spending
- Split transactions (V2)

### 5.4 Accounts & Net Worth
- Assets: checking, savings, investment, manual assets
- Liabilities: credit cards, loans, mortgage, manual liabilities
- Daily balance snapshot per account → net worth history chart

### 5.5 Income & Recurring
- Recurring detection on merchant + amount tolerance + cadence (weekly/biweekly/monthly/annual)
- User can confirm, dismiss, or manually add recurring items
- Upcoming-bills list for the next 30 days

### 5.6 Budgeting Tool ("Safe-to-Spend" hybrid — full spec in BLU-005)
- **Category budgets:** monthly limit per category; optional rollover of unspent (or overspent) amounts
- **Safe-to-Spend** = expected income this month − remaining recurring bills − planned goal contributions − remaining budgeted (non-discretionary) amounts
- **50/30/20 lens:** each category is tagged Need / Want / Savings; a report shows actual split against the 50/30/20 target
- Starter budget is suggested from the trailing 3-month average per category
- (V2) Zero-based mode, where every dollar of income is assigned to a category or goal
- (V2) Cash-flow forecast: projected daily balance for the next 60 days

### 5.7 Goals
- Savings goal: name, target amount, target date, linked account or manual contributions → % progress, required monthly contribution, on-track/behind status
- Spending limit: category + period + cap → progress bar with alerts at 80% and 100%
- Debt payoff goal (V2): target payoff date for a liability

### 5.8 Visualizations
- Spending by category (current month) — ranked horizontal bars with budget markers (BLU-004 §7.3)
- Month-over-month trend by category — stacked columns, top 6 + Other
- Year-over-year comparison (same month or YTD) — grouped bar
- Income vs. expense per month — bar + net line
- Net worth over time — area/line

---

## 6. Non-Functional Requirements

| Requirement | Target | Notes |
|:------------|:-------|:------|
| Performance | API p95 < 300ms for dashboard reads | Pre-aggregate monthly rollups if needed |
| Security | OWASP Top 10; tokens encrypted at rest; HTTPS only | Financial data, so treat as sensitive PII |
| Privacy | No real user financial data in the public repo, logs, or demo | Demo uses synthetic/sandbox data only |
| Accessibility | WCAG 2.1 AA | Required by GOV-003 |
| Testability | Unit + integration + E2E; CI on every push | Visible to resume reviewers |
| Cost | ~$0–15/month to run | Portfolio project |

---

## 7. Release Roadmap

### MVP (V1) — "One Honest Picture"

- [ ] Auth + TOTP 2FA + demo account + privacy policy + account deletion
- [ ] Aggregator integration (sandbox first, then real accounts)
- [ ] Transactions, categorization, rules
- [ ] Accounts list + net worth + history
- [ ] Recurring + income detection
- [ ] Category budgets with rollover + Safe-to-Spend
- [ ] Savings goals + spending limits
- [ ] Dashboard + MoM / YoY / income-vs-expense / net worth charts
- [ ] Deployed publicly with CI/CD

### V2 — "Plan Ahead"

- [ ] Zero-based budgeting mode
- [ ] Cash-flow forecast and what-if scenarios
- [ ] Debt payoff planner (avalanche / snowball)
- [ ] Split transactions, CSV/OFX import, manual assets
- [ ] Email / push alerts (budget thresholds, large transactions, low balance)

### V3 — "Smart & Mobile"

- [ ] LLM-assisted categorization and natural-language Q&A ("how much did I spend on dining in Q3?")
- [ ] Investment holdings detail, allocation, performance
- [ ] Installable PWA or React Native mobile app

---

## 8. Tech Stack Decisions

> Rows with a date are Human-confirmed. Remaining rows are PROPOSED pending the GOV-008 conversation. Hosting budget: ≤ $20/month (confirmed 2026-12-09).

| Layer | Technology | Blueprint | Decision Date |
|:------|:-----------|:----------|:--------------|
| **Platform** | Responsive web app (PWA-capable) | — | 2026-12-09 |
| **Database** | PostgreSQL | BLU-002 | PROPOSED |
| **Backend language** | C# 14 (.NET 10 LTS) | BLU-003 | 2026-12-09 |
| **Backend framework** | ASP.NET Core 10 Web API + EF Core 10 | BLU-003 | 2026-12-09 |
| **Auth** | HttpOnly-cookie sessions or JWT + refresh | BLU-003 | PROPOSED |
| **API contract** | OpenAPI 3.1 (generated TS client) | CON-002 | PROPOSED |
| **Aggregator** | `IAccountProvider` abstraction; Plaid (Sandbox for public/demo, Trial plan for owner's real accounts); SimpleFIN adapter as fallback | BLU-003 | PROPOSED |
| **Frontend language** | TypeScript | BLU-004 | PROPOSED |
| **Frontend framework** | React + Vite (SPA) + TanStack Query | BLU-004 | PROPOSED |
| **Styling / UI** | Tailwind CSS + shadcn/ui | BLU-004 | PROPOSED |
| **Charts** | Recharts | BLU-004 | PROPOSED |
| **Mobile** | N/A for MVP (PWA); React Native in V3 | — | PROPOSED |

---

## 9. Open Decisions

| # | Question | Impact | Status |
|:--|:---------|:-------|:-------|
| 1 | Platform: web vs. desktop vs. mobile | Determines every blueprint | RESOLVED 2026-12-09 — web |
| 2 | Backend language | BLU-003, agent boot docs | RESOLVED 2026-12-09 — C# / ASP.NET Core |
| 3 | Aggregator: Plaid vs. SimpleFIN vs. Teller | Integration design, cost, brokerage support | RESOLVED 2026-12-09 — `IAccountProvider` abstraction; Plaid (Sandbox + Trial) MVP, SimpleFIN V2, Teller rejected (RES-001) |
| 4 | Budgeting model | Schema (BLU-002) and core UX | RESOLVED 2026-12-09 — hybrid A+C+D; detailed in BLU-005 (APPROVED v1.0.0) |
| 5 | Single-user vs. multi-user | Auth complexity, demo strategy | RESOLVED 2026-12-09 — multi-user sign-up + demo account |
| 6 | Hosting target and budget | GOV-008 | RESOLVED 2026-12-09 — Azure Container Apps; ~$0–3/mo year 1, ~$16–23 after (slightly over $20 accepted) |
| 7 | Final product name | Global placeholder replace | RESOLVED 2026-12-09 — **Headroom**; repo `headroom`, fallback `headroom-finance` |
| 8 | Real-account linking for public sign-ups? | Plaid Trial is capped at 10 Items | RESOLVED 2026-12-09 — Plaid real = owner allowlist; Plaid Sandbox + demo = everyone; SimpleFIN (V2) = any user with own subscription |
| 9 | Provider model | Schema (connection.provider), sync design | RESOLVED 2026-12-09 — per-connection provider with admin enablement flags |
| 10 | Owner's real-data source: Plaid Trial (Plan A) vs. SimpleFIN + Schwab API + CSV (Plan B) | Which adapters ship in MVP; CSV import priority | OPEN — Plan A recommended with Plan B fallback; gated on the Human's Plaid Trial application (started 2026-12-09). Sprint plan: real linking lands in SPR-008; Plan B would be scheduled via EVO |
| 12 | Data retention and deletion | Privacy page text, SPR-008 purge job, account deletion | RESOLVED 2026-12-12 (Human approved): account data kept until the user deletes the account; deletion completes within 30 days, backups within 35 days; `audit_events` 13 months; Plaid connection removed and token revoked on disconnect; application logs 30 days with no financial data; demo user reset daily |
| 11 | Infrastructure (GOV-008 I-1..I-5) | Blueprints, backlog | RESOLVED 2026-12-09 — GOV-008 APPROVED |

---

> *"A product vision that can't be broken into tasks isn't a vision — it's a wish."*
