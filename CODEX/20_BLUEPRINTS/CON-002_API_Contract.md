---
id: CON-002
title: "API Contract — Headroom Routes and DTOs"
type: reference
status: APPROVED
owner: architect
agents: [developer, tester]
tags: [architecture, contract, api, routes, schemas]
related: [BLU-002, BLU-003, BLU-004, BLU-005, CON-001, PRJ-001]
created: 2026-12-09
updated: 2026-12-12
version: 1.0.2
---

> **Amendment log:**
> - v0.1.0 (2026-12-09): Initial draft covering the full MVP surface (PRJ-001 §3, §7 MVP).
> - v1.0.0 (2026-12-09): APPROVED by the Human.

> **BLUF:** These are all **90 MVP routes** across 14 groups, with request/response DTOs.
> - The **backend** implements exactly these.
> - The **frontend** calls only these.
> - **Transport rules** (cookies, CSRF, errors, casing, nulls, money, pagination, rate limits) are in **CON-001** and are not repeated here.
> - The generated `openapi.json` must match this document. CI diff-checks it.

# API Contract

> **APPROVED by the Human on 2026-12-09.**

> **"The route table is the law. If it's not in this document, it's not in the API."**

---

## How to Use This Document

1. **Backend Developer:** implement each route exactly: path, method, auth, request, responses. Do not add routes.
2. **Frontend Developer:** use generated types (`openapi-typescript`). The DTOs below define them; never hand-write API types.
3. **Changes:** open an `EVO-NNN`; Architect drafts; Human approves; amend this doc and bump the version.

### Notation

- DTOs are written in TypeScript syntax. `T | null` = always present, may be null.
- In **request** bodies, `field?:` means optional. In PATCH requests, an **omitted field is unchanged** and an **explicit `null` clears it** where the field is nullable.
- `Money` = number (2 dp, inflow +/outflow −, CON-001 §8). `Date` = `"YYYY-MM-DD"`. `Month` = `"YYYY-MM"`. `Instant` = ISO UTC. `Uuid` = string.
- **Auth column:**
  - `anon` = no session needed
  - `user` = any signed-in user (fallback policy)
  - `notDemo` = signed in, not the demo user
  - `realLinking` = MFA enrolled, email confirmed, and allowlisted
  - `admin` = the `admin` role
- **Every `user` route** can also return `401 unauthenticated` and `429 rate_limited`. **Every route taking `{id}`** returns `404 not_found` when the resource doesn't exist **or belongs to someone else**. These are not repeated per route.

### Error Codes Added by This Contract

These extend CON-001 §3.2, which allows feature-specific codes under the same HTTP statuses:

| HTTP | `code` | When |
|:-----|:-------|:-----|
| 409 | `category_in_use` | Deleting a category referenced by transactions or budgets (archive instead) |
| 409 | `month_closed` | Editing a closed budget month's plan |
| 403 | `demo_restricted` | A `notDemo` route called by the demo user |

---

## 1. Auth — `/api/auth` (behavior defined in CON-001 §2)

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| GET | `/api/auth/csrf` | anon | — | 204 + `XSRF-TOKEN` cookie |
| POST | `/api/auth/register` | anon | `RegisterRequest` | 202 `AcceptedDto` · 422 |
| POST | `/api/auth/confirm-email` | anon | `{ userId: Uuid, token: string }` | 204 · 400 `invalid_token` |
| POST | `/api/auth/resend-confirmation` | anon | `{ email: string }` | 202 `AcceptedDto` |
| POST | `/api/auth/login` | anon | `{ email: string, password: string }` | 200 `LoginResultDto` · 401 `invalid_credentials` · 403 `email_unconfirmed` · 429 |
| POST | `/api/auth/login/mfa` | anon (2FA cookie) | `{ code?: string, recoveryCode?: string }` (exactly one) | 200 `LoginResultDto` · 401 `invalid_credentials` |
| POST | `/api/auth/demo` | anon | — | 200 `LoginResultDto` |
| POST | `/api/auth/logout` | user | — | 204 |
| GET | `/api/auth/me` | user | — | 200 `MeDto` |
| POST | `/api/auth/forgot-password` | anon | `{ email: string }` | 202 `AcceptedDto` |
| POST | `/api/auth/reset-password` | anon | `{ email: string, token: string, newPassword: string }` | 204 · 400 `invalid_token` · 422 |

```ts
interface RegisterRequest { email: string; password: string; displayName: string; timeZone: string }  // IANA
interface AcceptedDto { message: string }   // always the same generic text
interface LoginResultDto { status: "signedIn" | "mfaRequired"; user: MeDto | null }
interface MeDto {
  id: Uuid; email: string; displayName: string; timeZone: string;
  isDemo: boolean; isAdmin: boolean; emailConfirmed: boolean;
  mfaEnabled: boolean; realLinkingEnabled: boolean;
  budgetWizardCompleted: boolean;
}
```

---

## 2. Profile & Security — `/api/me`

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| PATCH | `/api/me` | user | `{ displayName?: string, timeZone?: string }` | 200 `MeDto` · 422 |
| POST | `/api/me/change-password` | notDemo | `{ currentPassword: string, newPassword: string }` | 204 (other sessions revoked) · 401 `invalid_credentials` · 422 |
| GET | `/api/me/mfa` | user | — | 200 `{ enabled: boolean, recoveryCodesRemaining: number }` |
| POST | `/api/me/mfa/setup` | notDemo | — | 200 `{ sharedKey: string, authenticatorUri: string }` (`otpauth://`) |
| POST | `/api/me/mfa/enable` | notDemo | `{ code: string }` | 200 `{ recoveryCodes: string[] }` (shown once) · 422 |
| POST | `/api/me/mfa/disable` | notDemo | `{ password: string, code: string }` | 204 · 401 · 409 `conflict` if production connections exist |
| POST | `/api/me/mfa/recovery-codes` | notDemo | `{ code: string }` | 200 `{ recoveryCodes: string[] }` |
| POST | `/api/me/sessions/revoke-all` | user | — | 204 (current session also ends) |
| GET | `/api/me/security-events` | user | `?limit&cursor` | 200 `Page<SecurityEventDto>`: the user's own login and security history |
| DELETE | `/api/me` | notDemo | `{ password: string, code?: string }` (code required if MFA) | 204 (connections revoked at providers, all data deleted, session ended) · 401 |

```ts
interface SecurityEventDto {
  id: Uuid; occurredAt: Instant; eventType: string; outcome: "success" | "failure" | null;
  ipAddress: string | null; userAgent: string | null;
}   // failure_reason is NOT exposed
interface Page<T> { items: T[]; nextCursor: string | null }
```

---

## 3. Connections — `/api/connections`

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| GET | `/api/connections` | user | — | 200 `ConnectionDto[]` |
| POST | `/api/connections/link-token` | user (`realLinking` if `environment = "production"`) | `LinkTokenRequest` | 200 `{ linkToken: string, expiration: Instant }` · 403 `real_linking_disabled` / `mfa_required_for_action` |
| POST | `/api/connections/exchange` | user (`realLinking` for production) | `ExchangeRequest` + header `Idempotency-Key` | 201 `ConnectionDto` · 409 `duplicate_connection` · 502 `provider_unavailable` |
| POST | `/api/connections/{id}/sync` | user | — | 202 `AcceptedDto` · 409 `connection_reauth_required` · 429 |
| POST | `/api/connections/{id}/reconnected` | user | — | 204 (after Link update mode succeeds; sets `active` and queues sync) |
| DELETE | `/api/connections/{id}` | user | `?mode=keepHistory\|deleteData` (default `keepHistory`) | 204 |

```ts
interface LinkTokenRequest {
  provider: "plaid";                         // MVP
  environment: "sandbox" | "production";
  connectionId?: Uuid;                       // present = Link update mode (re-auth) for that connection
}
interface ExchangeRequest {
  provider: "plaid"; environment: "sandbox" | "production";
  publicToken: string;
  institutionId: string; institutionName: string;   // from Link onSuccess metadata
}
interface ConnectionDto {
  id: Uuid; provider: "plaid" | "simplefin" | "schwab"; environment: "sandbox" | "production";
  institutionName: string;
  status: "active" | "reauthRequired" | "error" | "disconnected";
  statusMessage: string | null;              // user-safe text, never raw provider output
  lastSyncedAt: Instant | null; consentExpiresAt: Instant | null;
  accounts: AccountSummaryDto[];
}
```

**Duplicate guard:** `exchange` checks `(provider, environment, institutionId)` against the user's active connections **before** calling Plaid's token exchange, and returns `409 duplicate_connection` without exchanging (RES-001 §1).

---

## 4. Accounts & Net Worth

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| GET | `/api/accounts` | user | `?includeHidden=false` | 200 `AccountDto[]` |
| GET | `/api/accounts/{id}` | user | — | 200 `AccountDto` |
| PATCH | `/api/accounts/{id}` | user | `{ name?, includeInNetWorth?, includeInBudget?, isHidden? }` | 200 `AccountDto` · 422 |
| GET | `/api/net-worth` | user | — | 200 `NetWorthDto` |
| GET | `/api/net-worth/history` | user | `?from=Date&to=Date&interval=day\|week\|month` (max 5 years; defaults: `to` = today in the user's time zone, `from` = `to` minus 1 year, `interval` = `day`; 422 if `from` > `to` or the span exceeds 5 years) | 200 `NetWorthPointDto[]` |

```ts
interface AccountSummaryDto { id: Uuid; name: string; mask: string | null; type: AccountType; subtype: string | null }
type AccountType = "depository" | "credit" | "loan" | "investment" | "other";
interface AccountDto extends AccountSummaryDto {
  connectionId: Uuid | null; institutionName: string | null; officialName: string | null;
  classification: "asset" | "liability";
  currentBalance: Money | null; availableBalance: Money | null; creditLimit: Money | null;
  balanceAsOf: Instant | null;
  netWorthContribution: Money;               // signed: liabilities negative
  includeInNetWorth: boolean; includeInBudget: boolean; isHidden: boolean;
  closedAt: Instant | null;
}
interface NetWorthDto {
  asOf: Instant; assets: Money; liabilities: Money; netWorth: Money;   // liabilities as a positive number
  changeVsLastMonth: Money | null;
  byType: { type: AccountType; classification: "asset" | "liability"; total: Money; accountCount: number }[];
}
interface NetWorthPointDto { date: Date; assets: Money; liabilities: Money; netWorth: Money }
```

---

## 5. Transactions — `/api/transactions`

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| GET | `/api/transactions` | user | `TransactionQuery` | 200 `Page<TransactionDto>` |
| GET | `/api/transactions/{id}` | user | — | 200 `TransactionDto` |
| PATCH | `/api/transactions/{id}` | user | `UpdateTransactionRequest` | 200 `UpdateTransactionResultDto` · 422 |
| POST | `/api/transactions/bulk-categorize` | user | `{ transactionIds: Uuid[] (1–200), categoryId: Uuid \| null }` | 200 `{ updatedCount: number }` · 422 |
| GET | `/api/transactions/export` | user | `?from=Date&to=Date` (max 3 years) | 200 `text/csv` attachment |

```ts
interface TransactionQuery {
  limit?: number; cursor?: string;
  from?: Date; to?: Date; accountId?: Uuid; categoryId?: Uuid;   // a group id includes its children
  uncategorized?: boolean; search?: string;                      // merchant/description/notes, ≤ 100 chars
  minAmount?: Money; maxAmount?: Money;                          // on the absolute value
  includePending?: boolean;                                      // default true
  includeExcluded?: boolean;                                     // default false
}
interface TransactionDto {
  id: Uuid; accountId: Uuid; accountName: string;
  postedDate: Date; authorizedDate: Date | null; isPending: boolean;
  amount: Money; description: string; merchantName: string | null;
  categoryId: Uuid | null; categoryName: string | null;
  categorySource: "user" | "rule" | "history" | "provider" | "none";
  isTransfer: boolean;                       // category kind = transfer OR transferPairId set
  recurringItemId: Uuid | null; isExcluded: boolean; notes: string | null;
}
interface UpdateTransactionRequest {
  categoryId?: Uuid | null; notes?: string | null; isExcluded?: boolean;
  createRule?: { matchField: "merchant" | "description"; matchType: "equals" | "contains" | "startsWith";
                 matchValue: string; applyToExisting: boolean };   // requires categoryId in the same request
}
interface UpdateTransactionResultDto { transaction: TransactionDto; ruleId: Uuid | null; otherTransactionsUpdated: number }
```

Setting `categoryId` marks `category_source = 'user'`; sync never overwrites it.

---

## 6. Categories & Rules

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| GET | `/api/categories` | user | `?includeArchived=false` | 200 `CategoryGroupDto[]` |
| POST | `/api/categories` | user | `CreateCategoryRequest` | 201 `CategoryDto` · 409 `conflict` (duplicate name) · 422 |
| PATCH | `/api/categories/{id}` | user | `{ name?, kind?, bucket?, sortOrder?, isArchived? }` | 200 `CategoryDto` · 422 |
| DELETE | `/api/categories/{id}` | user | — | 204 · 409 `category_in_use` |
| GET | `/api/rules` | user | — | 200 `RuleDto[]` (priority order) |
| POST | `/api/rules` | user | `RuleRequest` | 201 `RuleDto` · 422 |
| PATCH | `/api/rules/{id}` | user | `Partial<RuleRequest> & { isActive?: boolean }` | 200 `RuleDto` |
| DELETE | `/api/rules/{id}` | user | — | 204 |
| PUT | `/api/rules/order` | user | `{ ruleIds: Uuid[] }` (must be the complete set) | 204 · 422 |
| POST | `/api/rules/{id}/apply` | user | — | 200 `{ updatedCount: number }` (skips `user`-categorized transactions) |

```ts
type CategoryKind = "income" | "fixed" | "flexible" | "sinking" | "transfer";
type Bucket = "need" | "want" | "savings";
interface CategoryDto {
  id: Uuid; parentId: Uuid | null; name: string;
  kind: CategoryKind | null; bucket: Bucket | null;          // null on groups
  isArchived: boolean; sortOrder: number;
}
interface CategoryGroupDto extends CategoryDto { children: CategoryDto[] }
interface CreateCategoryRequest { parentId: Uuid | null; name: string; kind?: CategoryKind; bucket?: Bucket }  // shape rules per BLU-002 §3.7
interface RuleRequest {
  matchField: "merchant" | "description"; matchType: "equals" | "contains" | "startsWith"; matchValue: string;
  amountMin?: Money | null; amountMax?: Money | null; accountId?: Uuid | null; categoryId: Uuid;
}
interface RuleDto extends Required<RuleRequest> { id: Uuid; priority: number; isActive: boolean; categoryName: string }
```

---

## 7. Recurring & Income — `/api/recurring`

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| GET | `/api/recurring` | user | `?status=suggested\|confirmed\|dismissed&direction=income\|expense` | 200 `RecurringItemDto[]` |
| POST | `/api/recurring` | user | `RecurringRequest` | 201 `RecurringItemDto` · 422 |
| PATCH | `/api/recurring/{id}` | user | `Partial<RecurringRequest> & { status?: "confirmed" \| "dismissed" }` | 200 `RecurringItemDto` |
| DELETE | `/api/recurring/{id}` | user | — | 204 |
| GET | `/api/recurring/upcoming` | user | `?days=30` (1–90) | 200 `UpcomingItemDto[]` (confirmed only, by date) |

```ts
type Cadence = "weekly" | "biweekly" | "semimonthly" | "monthly" | "quarterly" | "annual";
interface RecurringRequest {
  direction: "income" | "expense"; name: string; expectedAmount: Money /* > 0 */; cadence: Cadence;
  nextExpectedDate: Date; categoryId?: Uuid | null; accountId?: Uuid | null; amountTolerancePct?: number;
}
interface RecurringItemDto extends RecurringRequest {
  id: Uuid; status: "suggested" | "confirmed" | "dismissed"; source: "detected" | "manual";
  lastSeenDate: Date | null; monthlyEquivalent: Money; occurrenceCount: number;
}
interface UpcomingItemDto { recurringItemId: Uuid; name: string; direction: "income" | "expense"; expectedDate: Date; expectedAmount: Money; isPaidThisPeriod: boolean }
```

---

## 8. Budget — `/api/budget` (BLU-005)

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| GET | `/api/budget/styles` | user | — | 200 `BudgetStyleDto[]` |
| GET | `/api/budget/profile` | user | — | 200 `BudgetProfileDto` |
| PUT | `/api/budget/profile` | user | `BudgetProfileRequest` | 200 `BudgetProfileDto` · 422 |
| GET | `/api/budget/months/{month}` | user | — | 200 `BudgetMonthDto` (unpersisted months are returned as a projection; **GET never writes**) |
| PUT | `/api/budget/months/{month}/lines/{categoryId}` | user | `{ plannedAmount: Money, rolloverMode: RolloverMode }` | 200 `BudgetMonthDto` · 409 `month_closed` · 422 |
| PUT | `/api/budget/months/{month}/income-override` | user | `{ amount: Money \| null }` | 200 `BudgetMonthDto` |
| POST | `/api/budget/months/{month}/copy-previous` | user | — | 200 `BudgetMonthDto` · 409 `month_closed` |
| GET | `/api/budget/safe-to-spend` | user | — | 200 `SafeToSpendDto` (current month, user's today) |
| GET | `/api/budget/wizard/proposal` | user | `?styleId=n` or `?needsPct&wantsPct&savingsPct` | 200 `WizardProposalDto` |
| GET | `/api/budget/wizard/suggest-style` | user | — | 200 `StyleSuggestionDto` |
| POST | `/api/budget/wizard/apply` | user | `WizardApplyRequest` | 200 `BudgetMonthDto` · 422 |

```ts
type RolloverMode = "none" | "surplus" | "surplusAndDeficit";
interface BudgetStyleDto { id: number; code: string; name: string; description: string; needsPct: number; wantsPct: number; savingsPct: number; isDefault: boolean }
interface BudgetProfileRequest {
  budgetStyleId: number | null;                    // null = custom
  needsPct: number; wantsPct: number; savingsPct: number;   // must sum to 100; must equal the style's when styleId set
  incomeMode: "recurring" | "median3m" | "min3m" | "manual"; manualMonthlyIncome: Money | null;
  safetyBuffer: Money; incomeLookaheadDays: number;          // 0–7
}
interface BudgetProfileDto extends BudgetProfileRequest { wizardCompletedAt: Instant | null }

interface BudgetMonthDto {
  month: Month; status: "open" | "closed" | "projected"; isCurrent: boolean;
  summary: BudgetSummaryDto;
  lens: LensDto;
  groups: { groupId: Uuid; groupName: string; lines: BudgetLineDto[] }[];
}
interface BudgetSummaryDto {                       // BLU-005 §2
  expectedIncome: Money; incomeReceived: Money;
  committed: Money; committedBreakdown: { fixed: Money; sinking: Money; goals: Money; safetyBuffer: Money };
  flexibleCarryIn: Money; flexiblePool: Money;
  flexibleSpent: Money; unassigned: Money;          // negative = over-committed
  warnings: { code: "overCommitted" | "styleInfeasible" | "noIncomeDetected"; message: string }[];
}
interface BudgetLineDto {
  categoryId: Uuid; categoryName: string; kind: "fixed" | "flexible" | "sinking"; bucket: Bucket;
  planned: Money; carryIn: Money; spent: Money /* positive number */; available: Money;
  percentUsed: number | null; alertLevel: "none" | "warning" | "over";   // 80% / 100%
  rolloverMode: RolloverMode;
  linkedRecurringItemIds: Uuid[];
}
interface LensDto {
  targets: { needs: number; wants: number; savings: number };
  plan: { needs: number; wants: number; savings: number; unassigned: number };      // % of expected income
  actual: { needs: number; wants: number; savings: number } | null;                 // null until income received
}
interface SafeToSpendDto {
  month: Month; today: Date; daysRemaining: number;
  safeToSpendMonth: Money; safeToSpendToday: Money;
  pace: "ahead" | "onPace" | "overPace"; expectedSpentByToday: Money; flexibleSpent: Money;
  explanation: string | null;                       // set when negative (BLU-005 §2.4)
  summary: BudgetSummaryDto;
}
interface WizardProposalDto {
  estimatedIncome: Money; incomeSource: "recurring" | "median3m" | "min3m" | "manual" | "none";
  currentActualSplit: { needs: number; wants: number; savings: number } | null;
  styles: { styleId: number; feasible: boolean; infeasibleReason: string | null }[];
  fixedLines: { categoryId: Uuid; name: string; bucket: Bucket; planned: Money; recurringItemId: Uuid | null }[];
  flexibleLines: { categoryId: Uuid; name: string; bucket: Bucket; median3m: Money; proposed: Money }[];
  savingsTarget: Money; plannedGoalContributions: Money; plannedSinking: Money;
  unassignedSavingsTarget: Money; suggestEmergencyFund: boolean;
  resultingSummary: BudgetSummaryDto; resultingLens: LensDto;
}
interface StyleSuggestionDto { recommendedStyleId: number; reason: string; currentActualSplit: { needs: number; wants: number; savings: number } | null }
interface WizardApplyRequest {
  month: Month; profile: BudgetProfileRequest;
  lines: { categoryId: Uuid; plannedAmount: Money; rolloverMode: RolloverMode }[];
  confirmRecurringItemIds: Uuid[];
  createEmergencyFund: { monthlyContribution: Money; targetAmount: Money; linkedAccountId: Uuid | null } | null;
}
```

---

## 9. Goals, Sinking Funds, Spending Limits

| Method | Path | Auth | Request | Responses |
|:-------|:-----|:-----|:--------|:----------|
| GET | `/api/goals` | user | `?status=active\|achieved\|archived` | 200 `GoalDto[]` |
| POST | `/api/goals` | user | `GoalRequest` | 201 `GoalDto` · 422 |
| GET | `/api/goals/{id}` | user | — | 200 `GoalDetailDto` |
| PATCH | `/api/goals/{id}` | user | `Partial<GoalRequest> & { status?: "active" \| "archived" }` | 200 `GoalDto` |
| DELETE | `/api/goals/{id}` | user | — | 204 |
| POST | `/api/goals/{id}/contributions` | user | `{ contributionDate: Date, amount: Money, note?: string, transactionId?: Uuid }` | 201 `GoalContributionDto` · 409 `conflict` if goal uses `accountBalance` mode |
| DELETE | `/api/goals/{id}/contributions/{contributionId}` | user | — | 204 |
| GET | `/api/sinking-funds` | user | — | 200 `SinkingFundDto[]` |
| POST | `/api/sinking-funds` | user | `SinkingFundRequest` (creates the `sinking` category + fund) | 201 `SinkingFundDto` · 422 |
| PATCH | `/api/sinking-funds/{id}` | user | `Partial<SinkingFundRequest>` | 200 `SinkingFundDto` |
| DELETE | `/api/sinking-funds/{id}` | user | `?archiveCategory=true` | 204 |
| GET | `/api/spending-limits` | user | — | 200 `SpendingLimitDto[]` (with current-period progress) |
| POST | `/api/spending-limits` | user | `SpendingLimitRequest` | 201 `SpendingLimitDto` · 422 |
| PATCH | `/api/spending-limits/{id}` | user | `Partial<SpendingLimitRequest> & { isActive?: boolean }` | 200 `SpendingLimitDto` |
| DELETE | `/api/spending-limits/{id}` | user | — | 204 |

```ts
interface GoalRequest {
  name: string; targetAmount: Money; targetDate: Date | null;
  progressMode: "accountBalance" | "contributions"; linkedAccountId: Uuid | null;
  plannedMonthlyContribution: Money | null; isEmergencyFund?: boolean;
}   // target_date or plannedMonthlyContribution required (BLU-002 ck_goal_plan)
interface GoalDto extends GoalRequest {
  id: Uuid; status: "active" | "achieved" | "archived";
  currentAmount: Money; percentComplete: number;
  requiredMonthlyContribution: Money | null;
  trackStatus: "onTrack" | "behind" | "achieved" | "noDeadline";
  projectedCompletionDate: Date | null;
}
interface GoalContributionDto { id: Uuid; contributionDate: Date; amount: Money; note: string | null; transactionId: Uuid | null }
interface GoalDetailDto extends GoalDto { contributions: GoalContributionDto[]; progressHistory: { date: Date; amount: Money }[] }
interface SinkingFundRequest { name: string; parentCategoryId: Uuid; bucket: Bucket; targetAmount: Money; dueDate: Date; recurrence: "none" | "annual" }
interface SinkingFundDto extends SinkingFundRequest { id: Uuid; categoryId: Uuid; balance: Money; monthlyContribution: Money; monthsRemaining: number; percentFunded: number }
interface SpendingLimitRequest { name: string; categoryId: Uuid | null; period: "week" | "month" | "year"; capAmount: Money }
interface SpendingLimitDto extends SpendingLimitRequest {
  id: Uuid; isActive: boolean; categoryName: string | null;
  periodStart: Date; periodEnd: Date; spent: Money; percentUsed: number; alertLevel: "none" | "warning" | "over";
}
```

---

## 10. Reports — `/api/reports` (all server-computed)

All reports exclude transfers, `is_excluded` transactions, and accounts with `include_in_budget = false`. Spending values are **positive numbers** (outflow magnitude net of refunds).

| Method | Path | Query | Response |
|:-------|:-----|:------|:---------|
| GET | `/api/reports/spending-by-category` | `month=Month`, `level=group\|category` | `CategorySpendDto[]` |
| GET | `/api/reports/month-over-month` | `from=Month&to=Month` (≤ 24 months), `categoryIds?=Uuid,Uuid` (≤ 10; default top 6 + "Other") | `SeriesReportDto` |
| GET | `/api/reports/year-over-year` | `year=YYYY&compareYear=YYYY`, `mode=monthly\|ytd`, `categoryId?` | `YoyReportDto` |
| GET | `/api/reports/income-vs-expense` | `from=Month&to=Month` (≤ 36) | `IncomeExpensePointDto[]` |
| GET | `/api/reports/fifty-thirty-twenty` | `from=Month&to=Month` (≤ 24) | `LensPointDto[]` |

Auth: `user` for all.

```ts
interface CategorySpendDto { categoryId: Uuid; name: string; bucket: Bucket | null; amount: Money; percentOfTotal: number; budgeted: Money | null }
interface SeriesReportDto { months: Month[]; series: { key: string; categoryId: Uuid | null; name: string; values: Money[] }[]; totals: Money[] }
interface YoyReportDto { labels: string[]; current: { year: number; values: Money[] }; compare: { year: number; values: Money[] }; changePct: (number | null)[] }
interface IncomeExpensePointDto { month: Month; income: Money; expense: Money; net: Money; savingsRatePct: number | null }
interface LensPointDto { month: Month; targets: { needs: number; wants: number; savings: number }; actual: { needs: number; wants: number; savings: number } | null }
```

---

## 11. Dashboard — `/api/dashboard`

| Method | Path | Auth | Response |
|:-------|:-----|:-----|:---------|
| GET | `/api/dashboard` | user | 200 `DashboardDto` (one call renders the landing page; p95 < 300 ms target, PRJ-001 §6) |

```ts
interface DashboardDto {
  safeToSpend: SafeToSpendDto;
  netWorth: { current: Money; changeVsLastMonth: Money | null; sparkline: NetWorthPointDto[] /* 12 monthly points */ };
  budget: { month: Month; flexibleSpent: Money; flexiblePool: Money; overBudgetCount: number; warningCount: number };
  topCategories: CategorySpendDto[];            // top 5 this month
  upcoming: UpcomingItemDto[];                  // next 7 days
  goals: GoalDto[];                             // up to 3 active, closest deadline first
  connectionsNeedingAttention: ConnectionDto[]; // reauthRequired or error
  needsWizard: boolean; lastSyncedAt: Instant | null;
}
```

---

## 12. Webhooks — `/api/webhooks`

| Method | Path | Auth | Behavior |
|:-------|:-----|:-----|:---------|
| POST | `/api/webhooks/plaid` | anon + `Plaid-Verification` JWT (BLU-003 §5) | 200 once recorded (processing is async and idempotent via `webhook_events`) · 401 on bad signature · 400 on malformed body. Handled: `TRANSACTIONS:SYNC_UPDATES_AVAILABLE`, `ITEM:ERROR`, `ITEM:PENDING_EXPIRATION`, `ITEM:USER_PERMISSION_REVOKED`, `HOLDINGS:DEFAULT_UPDATE`. Others are recorded and ignored |

---

## 13. Admin — `/api/admin` (policy `admin`)

| Method | Path | Request | Responses |
|:-------|:-----|:--------|:----------|
| GET | `/api/admin/users` | `?search=&limit&cursor` | 200 `Page<AdminUserDto>` |
| PUT | `/api/admin/users/{id}/real-linking` | `{ enabled: boolean }` | 204 (audited `real_linking_toggled`) |
| GET | `/api/admin/jobs` | `?jobName=&limit=50` | 200 `JobRunDto[]` |

```ts
interface AdminUserDto { id: Uuid; email: string; displayName: string; createdAt: Instant; emailConfirmed: boolean; mfaEnabled: boolean; realLinkingEnabled: boolean; isDemo: boolean; connectionCount: number }
interface JobRunDto { id: Uuid; jobName: string; startedAt: Instant; finishedAt: Instant | null; status: "running" | "succeeded" | "failed" | "skipped"; detail: unknown | null }
```

---

## 14. Health

| Method | Path | Auth | Response |
|:-------|:-----|:-----|:---------|
| GET | `/health/live` | anon | 200 `Healthy` (process up) |
| GET | `/health/ready` | anon | 200 / 503 (database reachable) |

---

## 15. Feature Traceability (PRJ-001 §3 → routes)

| PRJ-001 feature | Routes |
|:----------------|:-------|
| 1 Auth & user accounts | §1, §2 |
| 2 Account aggregation | §3, §12 |
| 3 Transactions & categorization | §5, §6 |
| 4 Accounts & net worth | §4 |
| 5 Income & recurring | §7 |
| 6 Budgeting tool | §8 |
| 7 Goals & limits | §9 |
| 8 Visualizations | §10, §11 |
| 9 Manual accounts & CSV import (P2, V2) | **Not in MVP contract**; added by EVO when scheduled |
| 10 Demo mode | `POST /api/auth/demo`, `demo_restricted` |

---

## Compliance Checklist

- [x] Every MVP feature in PRJ-001 §3 maps to routes (§15)
- [x] Method, path, auth, request, and responses for every route
- [x] All DTOs defined
- [x] Codes consistent with CON-001 §3.2 (+ extensions table)
- [x] Project-specific; no template residue
- [x] Amendment log started
- [x] Human approval (2026-12-09)
