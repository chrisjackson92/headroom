---
id: BLU-002
title: "Database Schema Blueprint — Headroom"
type: reference
status: APPROVED
owner: architect
agents: [developer, tester]
tags: [architecture, database, schema]
related: [PRJ-001, BLU-005, BLU-002-SD, GOV-003, GOV-008, RES-001, EVO-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.2.0
---

> **BLUF:** This is the authoritative PostgreSQL schema for Headroom: 21 tables (including `users`), plus the `idempotency_keys` table (EVO-002), the ASP.NET Core Identity companion tables, and the Data Protection key table. Everything a user owns carries `user_id` and is reachable only through a per-user EF Core query filter. Money is `NUMERIC(14,2)` with **inflow positive, outflow negative**. Provider credentials are stored only as envelope-encrypted bytes. If a column is not in this document, it does not exist.

> **APPROVED by the Human on 2026-12-09.** Schema changes now require an `EVO-` doc, Human sign-off, and a version bump.
>
> **Amendment log:**
> - v1.0.0 (2026-12-09): Human review changes:
>   - `audit_events` records every login attempt (success and failure) with the raw IP address, user agent, and attempted email
>   - `users.lockout_count` and `users.last_lockout_at` added for progressive lockout
>   - Default disconnect mode is keep-history
>   - Investment accounts excluded from budget by default (confirmed)

# Database Schema Blueprint

> **"The schema is the contract. If it's not a column, it's not a feature."**

---

## 1. Overview

### 1.1 Design Decisions

| Decision | Choice | Rationale |
|:---------|:-------|:----------|
| Database | PostgreSQL 16+ (Azure Flexible Server; Docker locally) | GOV-008 I-2 |
| ORM | EF Core 10 + Npgsql, migrations in `Headroom.Infrastructure` | Standard .NET; reversible migrations |
| Naming | `snake_case` tables/columns via `EFCore.NamingConventions` | Idiomatic Postgres; readable raw SQL |
| Primary keys | `UUID`, generated app-side as **UUID v7** (`Guid.CreateVersion7()`). DB default `gen_random_uuid()` as a fallback only | Time-sortable (good index locality), not guessable, safe to expose in URLs |
| Timestamps | `TIMESTAMPTZ`, always UTC | Instants are absolute; the user's time zone is applied in the domain layer |
| Calendar dates | `DATE` for transaction dates, snapshot dates, budget months | Banks report dates, not instants. Budget month = first day of month |
| Money | `NUMERIC(14,2)` ↔ C# `decimal`. **Never** `float`/`double` | Exact arithmetic |
| **Sign convention** | **Inflow = positive, outflow = negative** for transactions. Account balances are stored as the provider reports them (positive = amount owed for liabilities) and are signed by `classification` when computing net worth | Plaid reports outflows as positive; adapters **must negate** on ingest. One convention everywhere downstream |
| Enums | `TEXT` + `CHECK` constraint, mapped to C# enums with string converters | Readable data, easy migrations, no Postgres enum-alter pain |
| Auth storage | ASP.NET Core Identity (`IdentityUser<Guid>`), tables renamed to snake_case | Battle-tested hashing, lockout, TOTP 2FA, recovery codes |
| Tenant isolation | Every user-owned table has `user_id`. EF Core **global query filter** on the current user. Repositories never accept a `user_id` from the client | Defense against IDOR. Postgres RLS deferred (EVO candidate) |
| Secrets at rest | `encrypted_credential BYTEA` + `wrapped_data_key BYTEA` + `key_version` (GOV-008 §9) | Envelope encryption; the DB alone is not enough to decrypt |
| Soft delete | **Not used** except `categories.is_archived` and `accounts.closed_at`. Account deletion is hard delete with cascade | Simpler; satisfies the data-deletion requirement (RES-001 §7.5) |

### 1.2 Entity Overview

```
User ─┬─ BudgetProfile (1:1) ── BudgetStyle (seed)
      ├─ Connection ── Account ─┬─ Transaction ── Category, RecurringItem
      │                         └─ AccountBalanceSnapshot
      ├─ Account (manual, no connection)
      ├─ Category (2-level tree, copied from CategoryTemplate seed at sign-up)
      ├─ CategorizationRule ── Category
      ├─ RecurringItem ── Category
      ├─ BudgetMonth ── CategoryBudget ── Category
      ├─ SinkingFund ── Category
      ├─ SavingsGoal ── GoalContribution ── Transaction?
      ├─ SpendingLimit ── Category?
      └─ AuditEvent
System: BudgetStyle, CategoryTemplate, ProviderCategoryMap, WebhookEvent, JobRun, data_protection_keys
```

---

## 2. ER Diagram

```mermaid
erDiagram
    users ||--|| budget_profiles : has
    budget_styles ||--o{ budget_profiles : "selected by"
    users ||--o{ connections : owns
    connections ||--o{ accounts : provides
    users ||--o{ accounts : owns
    accounts ||--o{ transactions : contains
    accounts ||--o{ account_balance_snapshots : "history"
    users ||--o{ categories : owns
    categories ||--o{ categories : "parent of"
    categories ||--o{ transactions : classifies
    users ||--o{ categorization_rules : owns
    categories ||--o{ categorization_rules : "target of"
    users ||--o{ recurring_items : owns
    recurring_items ||--o{ transactions : "matched to"
    users ||--o{ budget_months : owns
    budget_months ||--o{ category_budgets : contains
    categories ||--o{ category_budgets : "budgeted in"
    categories ||--o| sinking_funds : "configured as"
    users ||--o{ savings_goals : owns
    savings_goals ||--o{ goal_contributions : receives
    accounts |o--o{ savings_goals : "linked to"
    users ||--o{ spending_limits : owns
    users ||--o{ audit_events : generates
```

---

## 3. Table Definitions

Common columns `created_at TIMESTAMPTZ NOT NULL DEFAULT now()` and `updated_at TIMESTAMPTZ NOT NULL DEFAULT now()` are listed as **[ts]**. `updated_at` is maintained by an EF Core `SaveChanges` interceptor, not a trigger.

### 3.1 `users` (ASP.NET Core Identity + Headroom columns)

These columns are managed by Identity: `id UUID PK`, `user_name`, `normalized_user_name` (unique), `email`, `normalized_email` (unique), `email_confirmed`, `password_hash`, `security_stamp`, `concurrency_stamp`, `phone_number`, `phone_number_confirmed`, `two_factor_enabled`, `lockout_end`, `lockout_enabled`, `access_failed_count`. Identity's companion tables are renamed `roles`, `user_roles`, `user_claims`, `user_logins`, `user_tokens` (holds the TOTP authenticator key and recovery codes), and `role_claims`.

Headroom additions:

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `display_name` | `TEXT` | `NOT NULL`, ≤ 80 chars | |
| `time_zone` | `TEXT` | `NOT NULL DEFAULT 'America/New_York'` | IANA ID; validated in the app against `TimeZoneInfo` |
| `is_demo` | `BOOLEAN` | `NOT NULL DEFAULT false` | The demo user is reset nightly (GOV-008 §8) |
| `real_linking_enabled` | `BOOLEAN` | `NOT NULL DEFAULT false` | Owner allowlist for production providers (PRJ-001 #8). Set by an admin only |
| `lockout_count` | `SMALLINT` | `NOT NULL DEFAULT 0` | Lockouts within the trailing 24 h; drives progressive lockout duration (CON-001). Reset to 0 after a successful login |
| `last_lockout_at` | `TIMESTAMPTZ` | `NULL` | |

Identity's built-in `access_failed_count` and `lockout_end` remain the counters for consecutive failures and the current lockout window. Lockout is set with `MaxFailedAccessAttempts = 5`, and failed TOTP codes count toward it.
| [ts] | | | |

### 3.2 `budget_styles` (seed, system)

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `SMALLINT` | `PK` | Stable seed IDs |
| `code` | `TEXT` | `NOT NULL UNIQUE` | e.g., `balanced` |
| `name` | `TEXT` | `NOT NULL` | |
| `description` | `TEXT` | `NOT NULL` | |
| `needs_pct` / `wants_pct` / `savings_pct` | `SMALLINT` | `NOT NULL`, each 0–100, `CHECK (needs_pct + wants_pct + savings_pct = 100)` | |
| `is_default` | `BOOLEAN` | `NOT NULL DEFAULT false` | Exactly one true (partial unique index) |
| `sort_order` | `SMALLINT` | `NOT NULL` | |

### 3.3 `budget_profiles` (1:1 with user)

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `user_id` | `UUID` | `PK, FK → users ON DELETE CASCADE` | |
| `budget_style_id` | `SMALLINT` | `NULL FK → budget_styles` | `NULL` = Custom |
| `needs_pct` / `wants_pct` / `savings_pct` | `SMALLINT` | `NOT NULL`, sum = 100 | Copied from the style, or entered for Custom |
| `income_mode` | `TEXT` | `NOT NULL DEFAULT 'recurring'`, `CHECK IN ('recurring','median_3m','min_3m','manual')` | BLU-005 §2.1 |
| `manual_monthly_income` | `NUMERIC(14,2)` | `NULL`, `CHECK (≥ 0)`. Required when `income_mode='manual'` | |
| `safety_buffer` | `NUMERIC(14,2)` | `NOT NULL DEFAULT 0`, `CHECK (≥ 0)` | |
| `income_lookahead_days` | `SMALLINT` | `NOT NULL DEFAULT 0`, `CHECK (0–7)` | BLU-005 §7 (end-of-month paycheck) |
| `wizard_completed_at` | `TIMESTAMPTZ` | `NULL` | |
| [ts] | | | |

### 3.4 `connections`

One linked login at one institution through one provider (a Plaid "Item").

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `provider` | `TEXT` | `NOT NULL CHECK IN ('plaid','simplefin','schwab')` | |
| `environment` | `TEXT` | `NOT NULL CHECK IN ('sandbox','production')` | |
| `external_item_id` | `TEXT` | `NULL` | Plaid `item_id`; NULL for providers without one |
| `institution_id` | `TEXT` | `NULL` | Provider's institution ID |
| `institution_name` | `TEXT` | `NOT NULL` | |
| `encrypted_credential` | `BYTEA` | `NOT NULL` | AES-256-GCM ciphertext (nonce + tag included) of the access token / Access URL / refresh token |
| `wrapped_data_key` | `BYTEA` | `NOT NULL` | DEK wrapped by the Key Vault key |
| `key_version` | `TEXT` | `NOT NULL` | Key Vault key version, for rotation |
| `status` | `TEXT` | `NOT NULL DEFAULT 'active'`, `CHECK IN ('active','reauth_required','error','disconnected')` | |
| `status_detail` | `TEXT` | `NULL` | Sanitized provider error code; **no tokens** |
| `sync_cursor` | `TEXT` | `NULL` | Plaid `/transactions/sync` cursor |
| `last_synced_at` | `TIMESTAMPTZ` | `NULL` | |
| `consent_expires_at` | `TIMESTAMPTZ` | `NULL` | Schwab 7-day refresh token; Plaid consent expiry where applicable |
| [ts] | | | |

```sql
CREATE UNIQUE INDEX ux_connections_item ON connections (provider, environment, external_item_id)
    WHERE external_item_id IS NOT NULL;
-- Prevents duplicate Items, which burn Plaid Trial slots (RES-001 §1)
CREATE UNIQUE INDEX ux_connections_user_institution ON connections (user_id, provider, environment, institution_id)
    WHERE status <> 'disconnected' AND institution_id IS NOT NULL;
CREATE INDEX ix_connections_user ON connections (user_id);
```

### 3.5 `accounts`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `connection_id` | `UUID` | `NULL FK → connections ON DELETE SET NULL` | NULL = manual account, or history kept after disconnect |
| `external_account_id` | `TEXT` | `NULL` | |
| `name` | `TEXT` | `NOT NULL` | User-editable display name |
| `official_name` | `TEXT` | `NULL` | |
| `mask` | `TEXT` | `NULL`, ≤ 4 chars | Last 4 digits only. **Full account numbers are never stored** |
| `type` | `TEXT` | `NOT NULL CHECK IN ('depository','credit','loan','investment','other')` | |
| `subtype` | `TEXT` | `NULL` | e.g., `checking`, `savings`, `401k`, `mortgage` |
| `classification` | `TEXT` | `NOT NULL CHECK IN ('asset','liability')` | Derived from `type` at ingest; manual accounts choose |
| `currency` | `CHAR(3)` | `NOT NULL DEFAULT 'USD'` | MVP: USD only |
| `current_balance` | `NUMERIC(14,2)` | `NULL` | Provider's value (liabilities: positive = owed) |
| `available_balance` | `NUMERIC(14,2)` | `NULL` | |
| `credit_limit` | `NUMERIC(14,2)` | `NULL` | |
| `balance_as_of` | `TIMESTAMPTZ` | `NULL` | |
| `include_in_net_worth` | `BOOLEAN` | `NOT NULL DEFAULT true` | |
| `include_in_budget` | `BOOLEAN` | `NOT NULL DEFAULT true` | Default **false** for `investment` (trades are not spending) |
| `is_hidden` | `BOOLEAN` | `NOT NULL DEFAULT false` | |
| `closed_at` | `TIMESTAMPTZ` | `NULL` | |
| [ts] | | | |

```sql
CREATE UNIQUE INDEX ux_accounts_external ON accounts (connection_id, external_account_id)
    WHERE connection_id IS NOT NULL;
CREATE INDEX ix_accounts_user ON accounts (user_id);
```

### 3.6 `account_balance_snapshots`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `account_id` | `UUID` | `PK (account_id, snapshot_date)`, `FK → accounts ON DELETE CASCADE` | |
| `snapshot_date` | `DATE` | `PK` | In the user's time zone |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | Denormalized for the query filter and the net worth query |
| `balance` | `NUMERIC(14,2)` | `NOT NULL` | Same sign semantics as `accounts.current_balance` |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL DEFAULT now()` | |

```sql
CREATE INDEX ix_snapshots_user_date ON account_balance_snapshots (user_id, snapshot_date);
```

### 3.7 `categories` (per user, 2-level tree)

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `parent_id` | `UUID` | `NULL FK → categories ON DELETE CASCADE` | NULL = group (top level) |
| `template_code` | `TEXT` | `NULL` | Set when copied from `category_templates`; drives provider mapping |
| `name` | `TEXT` | `NOT NULL`, ≤ 60 chars | |
| `kind` | `TEXT` | `NULL CHECK IN ('income','fixed','flexible','sinking','transfer')` | BLU-005 §1.1 |
| `bucket` | `TEXT` | `NULL CHECK IN ('need','want','savings')` | BLU-005 §1.2 |
| `is_archived` | `BOOLEAN` | `NOT NULL DEFAULT false` | Archive instead of delete when history exists |
| `sort_order` | `SMALLINT` | `NOT NULL DEFAULT 0` | |
| [ts] | | | |

```sql
ALTER TABLE categories ADD CONSTRAINT ck_categories_shape CHECK (
  (parent_id IS NULL AND kind IS NULL AND bucket IS NULL)                     -- group
  OR (parent_id IS NOT NULL AND kind IN ('income','transfer') AND bucket IS NULL)
  OR (parent_id IS NOT NULL AND kind IN ('fixed','flexible','sinking') AND bucket IS NOT NULL)
);
CREATE UNIQUE INDEX ux_categories_name ON categories (user_id, parent_id, lower(name)) NULLS NOT DISTINCT WHERE NOT is_archived;  -- EVO-004: group names are unique too
CREATE UNIQUE INDEX ux_categories_template ON categories (user_id, template_code) WHERE template_code IS NOT NULL;
```

Depth is limited to 2 in the domain layer: a group's parent must be NULL. At sign-up, `CategoryProvisioner` copies all `category_templates` rows into the user's categories.

### 3.8 `transactions`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `account_id` | `UUID` | `NOT NULL FK → accounts ON DELETE CASCADE` | |
| `external_transaction_id` | `TEXT` | `NULL` | Provider ID |
| `pending_external_id` | `TEXT` | `NULL` | Plaid `pending_transaction_id`. Links a posted transaction to its pending one so the pending row is replaced (BLU-005 §7) |
| `import_hash` | `TEXT` | `NULL` | SHA-256 of (account, date, amount, description, ordinal) for CSV imports (V2) |
| `is_pending` | `BOOLEAN` | `NOT NULL DEFAULT false` | |
| `posted_date` | `DATE` | `NOT NULL` | Budget month is derived from this |
| `authorized_date` | `DATE` | `NULL` | |
| `amount` | `NUMERIC(14,2)` | `NOT NULL`, `CHECK (amount <> 0)` | **+ inflow / − outflow** |
| `currency` | `CHAR(3)` | `NOT NULL DEFAULT 'USD'` | |
| `description` | `TEXT` | `NOT NULL` | Raw provider description |
| `merchant_name` | `TEXT` | `NULL` | Cleaned merchant |
| `merchant_key` | `TEXT` | `NULL` | Normalized (lowercase, no store numbers); used by rules and recurring detection |
| `provider_category` | `TEXT` | `NULL` | e.g., Plaid PFC detailed `FOOD_AND_DRINK_GROCERIES` |
| `category_id` | `UUID` | `NULL FK → categories ON DELETE SET NULL` | NULL = Uncategorized |
| `category_source` | `TEXT` | `NOT NULL DEFAULT 'none'`, `CHECK IN ('user','rule','history','provider','none')` | Precedence per PRJ-001 §5.3. `user` is never overwritten by sync |
| `recurring_item_id` | `UUID` | `NULL FK → recurring_items ON DELETE SET NULL` | |
| `transfer_pair_id` | `UUID` | `NULL` | Same value on both legs of a detected internal transfer |
| `is_excluded` | `BOOLEAN` | `NOT NULL DEFAULT false` | User-hidden from all budgets and reports |
| `notes` | `TEXT` | `NULL`, ≤ 500 chars | |
| [ts] | | | |

```sql
CREATE UNIQUE INDEX ux_tx_external ON transactions (account_id, external_transaction_id)
    WHERE external_transaction_id IS NOT NULL;
CREATE UNIQUE INDEX ux_tx_import ON transactions (account_id, import_hash) WHERE import_hash IS NOT NULL;
CREATE INDEX ix_tx_user_date ON transactions (user_id, posted_date DESC);
CREATE INDEX ix_tx_user_category_date ON transactions (user_id, category_id, posted_date);
CREATE INDEX ix_tx_account_date ON transactions (account_id, posted_date DESC);
CREATE INDEX ix_tx_user_merchant ON transactions (user_id, merchant_key) WHERE merchant_key IS NOT NULL;
```

### 3.9 `categorization_rules`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `priority` | `INTEGER` | `NOT NULL` | Lower runs first; first match wins |
| `match_field` | `TEXT` | `NOT NULL CHECK IN ('merchant','description')` | |
| `match_type` | `TEXT` | `NOT NULL CHECK IN ('equals','contains','starts_with')` | **No regex**: avoids ReDoS and keeps behavior predictable |
| `match_value` | `TEXT` | `NOT NULL`, 1–100 chars | Case-insensitive comparison |
| `amount_min` / `amount_max` | `NUMERIC(14,2)` | `NULL`; if both set, `amount_min ≤ amount_max` | Compared against the absolute amount |
| `account_id` | `UUID` | `NULL FK → accounts ON DELETE CASCADE` | Optional scope |
| `category_id` | `UUID` | `NOT NULL FK → categories ON DELETE CASCADE` | |
| `is_active` | `BOOLEAN` | `NOT NULL DEFAULT true` | |
| [ts] | | | |

```sql
CREATE INDEX ix_rules_user_priority ON categorization_rules (user_id, priority) WHERE is_active;
```

### 3.10 `recurring_items`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `direction` | `TEXT` | `NOT NULL CHECK IN ('income','expense')` | |
| `name` | `TEXT` | `NOT NULL` | |
| `merchant_key` | `TEXT` | `NULL` | Matching key |
| `category_id` | `UUID` | `NULL FK → categories ON DELETE SET NULL` | |
| `account_id` | `UUID` | `NULL FK → accounts ON DELETE SET NULL` | |
| `cadence` | `TEXT` | `NOT NULL CHECK IN ('weekly','biweekly','semimonthly','monthly','quarterly','annual')` | |
| `expected_amount` | `NUMERIC(14,2)` | `NOT NULL`, `CHECK (> 0)` | Absolute value; sign comes from `direction` |
| `amount_tolerance_pct` | `SMALLINT` | `NOT NULL DEFAULT 10`, `CHECK (0–50)` | |
| `next_expected_date` | `DATE` | `NULL` | |
| `last_seen_date` | `DATE` | `NULL` | |
| `status` | `TEXT` | `NOT NULL DEFAULT 'suggested'`, `CHECK IN ('suggested','confirmed','dismissed')` | Only `confirmed` items feed STS |
| `source` | `TEXT` | `NOT NULL CHECK IN ('detected','manual')` | |
| [ts] | | | |

```sql
CREATE INDEX ix_recurring_user_status ON recurring_items (user_id, status);
CREATE UNIQUE INDEX ux_recurring_detected ON recurring_items (user_id, direction, merchant_key, cadence)
    WHERE source = 'detected' AND merchant_key IS NOT NULL;
```

### 3.11 `budget_months`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `month` | `DATE` | `NOT NULL`, `CHECK (EXTRACT(DAY FROM month) = 1)` | First day of the month |
| `status` | `TEXT` | `NOT NULL DEFAULT 'open'`, `CHECK IN ('open','closed')` | |
| `expected_income_override` | `NUMERIC(14,2)` | `NULL` | Per-month manual override (BLU-005 §2.1) |
| `closed_at` | `TIMESTAMPTZ` | `NULL` | Set by the `close-months` job |
| [ts] | | | |

```sql
CREATE UNIQUE INDEX ux_budget_months ON budget_months (user_id, month);
```

### 3.12 `category_budgets`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `budget_month_id` | `UUID` | `NOT NULL FK → budget_months ON DELETE CASCADE` | |
| `category_id` | `UUID` | `NOT NULL FK → categories ON DELETE CASCADE` | Must be a leaf of kind `fixed`, `flexible`, or `sinking` (domain-enforced) |
| `planned_amount` | `NUMERIC(14,2)` | `NOT NULL`, `CHECK (≥ 0)` | Limit (flexible), plan (fixed), or contribution (sinking) |
| `rollover_mode` | `TEXT` | `NOT NULL DEFAULT 'none'`, `CHECK IN ('none','surplus','surplus_and_deficit')` | Sinking categories are always treated as `surplus_and_deficit` |
| `carry_in` | `NUMERIC(14,2)` | `NOT NULL DEFAULT 0` | Written when the prior month closes (BLU-005 §3) |
| [ts] | | | |

```sql
CREATE UNIQUE INDEX ux_category_budgets ON category_budgets (budget_month_id, category_id);
```

### 3.13 `sinking_funds`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `category_id` | `UUID` | `NOT NULL UNIQUE FK → categories ON DELETE CASCADE` | Category kind must be `sinking` |
| `target_amount` | `NUMERIC(14,2)` | `NOT NULL`, `CHECK (> 0)` | |
| `due_date` | `DATE` | `NOT NULL` | |
| `recurrence` | `TEXT` | `NOT NULL DEFAULT 'none'`, `CHECK IN ('none','annual')` | `annual` rolls `due_date` forward one year after it passes |
| [ts] | | | |

### 3.14 `savings_goals`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `name` | `TEXT` | `NOT NULL`, ≤ 80 chars | |
| `target_amount` | `NUMERIC(14,2)` | `NOT NULL`, `CHECK (> 0)` | |
| `target_date` | `DATE` | `NULL` | NULL = no deadline (then a planned contribution is required) |
| `progress_mode` | `TEXT` | `NOT NULL CHECK IN ('account_balance','contributions')` | |
| `linked_account_id` | `UUID` | `NULL FK → accounts ON DELETE SET NULL` | Required when `progress_mode = 'account_balance'` |
| `baseline_amount` | `NUMERIC(14,2)` | `NOT NULL DEFAULT 0` | Account balance already present at creation, which does not count toward the goal |
| `planned_monthly_contribution` | `NUMERIC(14,2)` | `NULL`, `CHECK (≥ 0)` | NULL = auto `(target − current) / months_remaining` |
| `status` | `TEXT` | `NOT NULL DEFAULT 'active'`, `CHECK IN ('active','achieved','archived')` | |
| `is_emergency_fund` | `BOOLEAN` | `NOT NULL DEFAULT false` | Wizard auto-creates one (BLU-005 §5) |
| [ts] | | | |

```sql
ALTER TABLE savings_goals ADD CONSTRAINT ck_goal_link CHECK (
  progress_mode <> 'account_balance' OR linked_account_id IS NOT NULL);
ALTER TABLE savings_goals ADD CONSTRAINT ck_goal_plan CHECK (
  target_date IS NOT NULL OR planned_monthly_contribution IS NOT NULL);
CREATE INDEX ix_goals_user_status ON savings_goals (user_id, status);
```

### 3.15 `goal_contributions`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `goal_id` | `UUID` | `NOT NULL FK → savings_goals ON DELETE CASCADE` | |
| `contribution_date` | `DATE` | `NOT NULL` | |
| `amount` | `NUMERIC(14,2)` | `NOT NULL`, `CHECK (amount <> 0)` | Negative = withdrawal |
| `transaction_id` | `UUID` | `NULL FK → transactions ON DELETE SET NULL` | Optional link to the transfer that funded it |
| `note` | `TEXT` | `NULL` | |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL DEFAULT now()` | |

```sql
CREATE INDEX ix_contrib_goal_date ON goal_contributions (goal_id, contribution_date);
```

### 3.16 `spending_limits`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NOT NULL FK → users ON DELETE CASCADE` | |
| `name` | `TEXT` | `NOT NULL` | |
| `category_id` | `UUID` | `NULL FK → categories ON DELETE CASCADE` | NULL = all flexible spending. A group category includes its children |
| `period` | `TEXT` | `NOT NULL CHECK IN ('week','month','year')` | Weeks start Monday in the user's time zone |
| `cap_amount` | `NUMERIC(14,2)` | `NOT NULL`, `CHECK (> 0)` | |
| `is_active` | `BOOLEAN` | `NOT NULL DEFAULT true` | |
| [ts] | | | |

Alert thresholds are fixed at 80% and 100% for MVP (PRJ-001 §5.7).

### 3.17 `audit_events`

| Column | Type | Constraints | Notes |
|:-------|:-----|:------------|:------|
| `id` | `UUID` | `PK` | |
| `user_id` | `UUID` | `NULL FK → users ON DELETE SET NULL` | NULL for attempts against unknown emails |
| `event_type` | `TEXT` | `NOT NULL CHECK IN (…list below…)` | |
| `outcome` | `TEXT` | `NULL CHECK IN ('success','failure')` | Required for login and MFA events |
| `failure_reason` | `TEXT` | `NULL CHECK IN ('bad_password','unknown_user','locked_out','mfa_failed','email_unconfirmed','rate_limited')` | Stored internally only. **Never** returned to the client, which always gets a generic "invalid credentials" (CON-001) |
| `attempted_email` | `TEXT` | `NULL`, ≤ 256 chars, normalized lowercase | The identifier submitted on login attempts. Lets attacks on unknown or misspelled emails be seen |
| `ip_address` | `INET` | `NULL` | Client IP from the **trusted** forwarded header (see note) |
| `user_agent` | `TEXT` | `NULL`, truncated to 256 chars | |
| `detail` | `JSONB` | `NULL` | e.g., `{"lockout_minutes":15,"lockout_count":1}`. No secrets or financial values. **Passwords and TOTP codes are never logged** |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL DEFAULT now()` | |

**Event types:**
- **Login and session:** `login_attempt` (every attempt, success or failure), `logout`, `lockout_started`, `lockout_cleared`
- **Account security:** `password_changed`, `password_reset_requested`, `mfa_enabled`, `mfa_disabled`, `mfa_challenge` (success or failure), `recovery_code_used`
- **Data:** `connection_linked`, `connection_removed`, `real_linking_toggled`, `data_exported`, `account_deleted`

```sql
CREATE INDEX ix_audit_user_time  ON audit_events (user_id, created_at DESC);
CREATE INDEX ix_audit_ip_time    ON audit_events (ip_address, created_at DESC) WHERE event_type = 'login_attempt';
CREATE INDEX ix_audit_email_time ON audit_events (attempted_email, created_at DESC) WHERE event_type = 'login_attempt';
```

> [!IMPORTANT]
> **Trusted client IP.** The API runs behind Azure Container Apps ingress, so the socket IP is the proxy's. Use ASP.NET Core `ForwardedHeadersMiddleware` and trust only the ingress (`KnownNetworks` set to the Container Apps environment range). A client-supplied `X-Forwarded-For` must not be able to spoof the logged IP or bypass per-IP rate limits. The Tester verifies this.

**Retention and privacy:**
- Rows are kept for 1 year, then purged by a job.
- The privacy policy must state that login IP addresses and user agents are recorded for security.
- On account deletion, `user_id` and `attempted_email` are set to NULL. `ip_address` is kept until normal purge as a security record not linked to an identity.

**Lockout fields:** see `users.lockout_count` (§3.1). The lockout policy itself is defined in CON-001 §Auth.

### 3.18 System Tables

| Table | Columns | Notes |
|:------|:--------|:------|
| `category_templates` (seed) | `code TEXT PK`, `parent_code TEXT NULL FK → category_templates`, `name`, `kind`, `bucket`, `sort_order` | Same shape constraint as `categories` |
| `provider_category_map` (seed) | `provider TEXT`, `provider_category TEXT`, `template_code TEXT FK → category_templates`; `PK (provider, provider_category)` | Lookup tries the detailed code first, then the primary |
| `webhook_events` | `id UUID PK`, `provider TEXT`, `dedupe_key TEXT`, `received_at TIMESTAMPTZ`, `processed_at TIMESTAMPTZ NULL`, `status TEXT CHECK IN ('received','processed','failed')`, `payload JSONB` | `UNIQUE (provider, dedupe_key)` for idempotency. Payload must contain no tokens; retained 30 days |
| `job_runs` | `id UUID PK`, `job_name TEXT`, `started_at`, `finished_at NULL`, `status TEXT CHECK IN ('running','succeeded','failed','skipped')` (EVO-004), `detail JSONB NULL` | Index `(job_name, started_at DESC)`; retained 90 days |
| `data_protection_keys` | Per `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` | Persists cookie and antiforgery keys across replicas and restarts |
| `idempotency_keys` (EVO-002) | `user_id UUID FK → users ON DELETE CASCADE`, `key UUID`, `request_hash TEXT NOT NULL` (SHA-256 of method + path + body), `status_code SMALLINT NULL` (NULL = in flight), `response_body JSONB NULL` (never contains secrets), `created_at TIMESTAMPTZ NOT NULL DEFAULT now()`; `PK (user_id, key)` | Backs CON-001 §8 `Idempotency-Key`. Same key + different hash → 422 `validation_failed`; in-flight replay → 409 `conflict`. Purged after 24 h by `purge-retention` |

---

## 4. Index Summary

| Query pattern | Index |
|:--------------|:------|
| Transaction list, newest first | `ix_tx_user_date` |
| Monthly spend by category (budget, MoM/YoY reports) | `ix_tx_user_category_date` |
| Account detail register | `ix_tx_account_date` |
| Rule matching and recurring detection | `ix_tx_user_merchant` |
| Idempotent sync upsert | `ux_tx_external`, `ux_tx_import` |
| Net worth history | `ix_snapshots_user_date` |
| Duplicate Item prevention | `ux_connections_item`, `ux_connections_user_institution` |
| Budget page | `ux_budget_months`, `ux_category_budgets` |
| Idempotent connection exchange (CON-001 §8) | `idempotency_keys` PK |

Rules: no speculative indexes. Every new index must name a query in CON-002.

---

## 5. Data Lifecycle

| Event | Behavior |
|:------|:---------|
| Sign-up | Create `budget_profiles` (default style), copy `category_templates` → `categories` |
| Disconnect (keep history), **the default** (Human-confirmed 2026-12-09) | Provider revocation (`/item/remove`); `connections.status = 'disconnected'`; credential bytes overwritten with an empty array; accounts kept |
| Disconnect (delete data) | Revoke, then delete the connection; accounts cascade via an explicit delete; transactions and snapshots cascade |
| Account deletion (user) | Revoke all connections at providers, then `DELETE FROM users` → full cascade; audit rows keep NULL `user_id` |
| Demo reset | Delete and re-seed the demo user's data nightly (BLU-002-SD §4) |

---

## 6. Migration Governance

1. Every schema change requires an update to this blueprint, which is the source of truth.
2. EF Core migrations only. Each must have a working `Down()`, and must be tested in CI against a Testcontainers Postgres instance.
3. No column renames or drops without Human approval.
4. Seed data is applied by migration (`HasData`) for system tables; per-user provisioning is application code.

---

## 7. Compliance Checklist

- [x] All tables documented with column types and constraints
- [x] All foreign keys documented with ON DELETE behavior
- [x] All indexes justified by a query pattern
- [x] ER diagram
- [ ] Seed data SQL verified runnable (BLU-002-SD; verified by the Developer in SPR-001)
- [x] No placeholder text
- [x] Frontmatter complete
