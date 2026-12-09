---
id: BLU-005
title: "Budgeting Engine Blueprint — Category Budgets + Safe-to-Spend + 50/30/20 Lens"
type: reference
status: APPROVED
owner: architect
agents: [coder, tester]
tags: [architecture, budgeting, domain-logic]
related: [PRJ-001, BLU-002, BLU-003, CON-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.1
---

> **BLUF:** Budgeting is a hybrid of three ideas. **Category budgets with rollover** are the building block. **Safe-to-Spend** (STS) is the headline number: what you can spend this month after money for bills and savings has been set aside. A **50/30/20 lens** grades the plan and your actual spending. All calculations are pure functions of transactions, recurring items, goals, and budget settings, so they are deterministic and unit-testable.

# Budgeting Engine Blueprint

> **"Pay the bills, pay yourself, then spend what's left without guilt."**

---

## 1. Core Concepts

### 1.1 Category Kinds

Every category has exactly one **kind**, which controls how the engine treats it.

| Kind | Examples | Budget behavior | Counts toward STS? |
|:-----|:---------|:----------------|:-------------------|
| `income` | Paycheck, interest, side gig | Not budgeted; feeds expected income | Adds |
| `fixed` | Rent, car payment, phone, insurance, subscriptions | Planned amount usually comes from a linked recurring item | Committed (set aside up front) |
| `flexible` | Groceries, dining, gas, shopping, entertainment | Monthly limit, optional rollover | Spending reduces STS |
| `sinking` | Annual car registration, holidays, vacation, annual insurance premium | Saves toward a non-monthly expense by a due date | Committed (monthly contribution) |
| `transfer` | Credit card payment, moving money between own accounts | Ignored | Ignored |

Unbudgeted spending in a category with no limit is treated as `flexible` with a limit of $0. It still reduces STS.

### 1.2 50/30/20 Bucket

Every non-income, non-transfer category also carries a **bucket** tag: `need`, `want`, or `savings`. The bucket is independent of kind. For example, groceries are `flexible` + `need`, and a streaming subscription is `fixed` + `want`. Savings goals and sinking funds default to `savings`.

### 1.3 Savings Goals

A goal has a target amount, a target date, and a funding source: either a linked account balance or manual contributions. Its **planned monthly contribution** is either user-set or calculated as `(target − current) / months_remaining`. Planned contributions are committed money.

---

## 2. Monthly Calculations

All amounts are for budget month **M** in the user's time zone, as of today, day **d**.

### 2.1 Expected Income (`I`)

`I = received income so far in M + expected remaining income from confirmed recurring income streams`

- If there are no confirmed income streams, fall back to the **median** monthly income over the trailing 3 months.
- **Variable-income option:** use the **minimum** of the trailing 3 months instead, so the estimate errs on the low side.
- A manual override is always allowed.
- If actual income received exceeds `I`, use the actual amount.

### 2.2 Committed Money (`C`)

`C = Σ fixed max(planned, actual) + Σ sinking monthly contribution + Σ goal planned contributions + safety buffer`

- `max(planned, actual)` means an unexpectedly high bill reduces STS automatically.
- The safety buffer is an optional user setting (default $0).

### 2.3 Flexible Pool (`P`)

`P = I − C + flexible carry-in`

Flexible carry-in is the sum of rollover amounts entering M from flexible categories (see §3). It can be negative if a category rolls over a deficit.

### 2.4 Safe-to-Spend

```
STS_month = P − flexible spending so far in M (including pending, net of refunds)
STS_today = STS_month / days remaining in M (including today)
```

- **Pace indicator:** compare flexible spending so far against `P × (d / days_in_month)` and label the result *ahead*, *on pace*, or *over pace*.
- **Negative STS** is shown in red with an explanation ("Committed bills and savings exceed expected income by $X").

### 2.5 Plan Health: Unassigned Money

`Unassigned = P − Σ flexible limits`

- **Positive:** money with no plan yet. Nudge the user to raise a limit, add to a goal, or leave it as slack. This prepares for the V2 zero-based mode, where the target is $0.
- **Negative:** the plan is over-committed. Show a warning before the month starts.

---

## 3. Category Budgets & Rollover

For each flexible or sinking category c in month M:

```
available(c, M) = limit(c, M) + carry_in(c, M) − spent(c, M)
carry_in(c, M+1) = rollover(available(c, M), mode(c))
```

| Rollover mode | `rollover(x)` | Use when |
|:--------------|:--------------|:---------|
| `none` (default for flexible) | `0` | A fresh start each month |
| `surplus` | `max(x, 0)` | Underspending builds a cushion |
| `surplus_and_deficit` | `x` | Strict envelopes: overspending is taken from next month |
| *(sinking — always)* | `x` | Sinking funds accumulate by definition |

- **Sinking funds:** the monthly contribution is `(target − balance) / months until due`. When the expense posts, it draws down the accumulated balance. The balance resets after the due date, or rolls into the next cycle for recurring sinking funds.
- **Limit alerts:** at 80% and 100% of `limit + carry_in`.
- **Storage:** carry-over is calculated when a month closes and stored on the month's record. This keeps reads O(1) and history auditable.
- **Recalculation (EVO-002):** plans for closed months are read-only (`409 month_closed`), but their transactions can still change (recategorization, late corrections, provider removals).
  - **Nightly:** the `close-months` job recalculates the **entire carry chain** for every user with a transaction in a closed month where `transactions.updated_at > budget_months.closed_at`. The job is idempotent.
  - **Current month:** always computed live.
  - **UI copy on closed months:** "Rollover amounts update overnight after changes to past months."

---

## 4. 50/30/20 Lens

| Bucket | Plan % | Actual % |
|:-------|:-------|:---------|
| Needs | Σ planned (fixed + flexible limits) in `need` ÷ I | Σ actual in `need` ÷ actual income |
| Wants | Same for `want` | Same for `want` |
| Savings | Goals + sinking + `savings` categories ÷ I | Actual contributions + transfers to savings/investment accounts + extra debt principal ÷ actual income |

- The targets come from the user's selected **budget style** (§4.1). The default is Balanced (50/30/20).
- The lens is shown on the Budget page (plan) and on Reports (actual, as a monthly trend).

### 4.1 Budget Style Presets

The user picks a style that matches how hard they want to save. The style sets the bucket targets, and the wizard sizes limits from it (§5.1). The style can be changed at any time; it affects future months only.

| Preset | Needs | Wants | Savings | Intended for |
|:-------|------:|------:|--------:|:-------------|
| Relaxed | 55 | 35 | 10 | Getting started; building the habit before squeezing |
| **Balanced (default)** | **50** | **30** | **20** | The classic rule |
| High cost of living | 60 | 20 | 20 | Housing eats a large share of income; savings protected by trimming wants |
| Saver | 50 | 20 | 30 | Building a down payment or emergency fund faster |
| Debt crusher | 50 | 15 | 35 | Savings bucket includes extra debt principal above minimum payments |
| Aggressive (FIRE) | 45 | 10 | 45 | Maximum savings rate; requires low fixed costs |
| Custom | user | user | user | Three values that must sum to 100 |

- Presets are **seed data** (BLU-002-SD), not hard-coded, so they can be tuned without a code change.
- The **"Suggest a style"** button computes the user's actual split over the trailing 3 months and recommends the preset that is feasible (§5.1) and raises savings the most without cutting wants by more than 10 points at once.

---

## 5. Starter Budget Wizard

1. **Income:** confirm detected paychecks, or enter take-home pay.
2. **Budget style:** choose a preset (default Balanced) or Custom. Show the user's current actual split next to each option.
3. **Bills:** confirm detected recurring expenses. Each becomes a `fixed` category plan tagged need or want.
4. **Goals and sinking funds:** add or confirm. The wizard shows the **savings target** in dollars (`savings% × I`) and how much of it is still unassigned. Any remainder is suggested as a contribution to an emergency fund goal, created automatically if none exists.
5. **Flexible limits:** auto-sized from the style (§5.1), editable.
6. **Review:** show STS, Unassigned, the plan split vs. the style targets, and any feasibility warnings. Save.

### 5.1 Sizing Flexible Limits from a Style

For each bucket b in {need, want}:

```
room_b = target%_b × I − Σ fixed planned in bucket b
limit(c) = room_b × median(c) / Σ median(all flexible categories in b)    → rounded down to $10
```

- **Distribution** is proportional to the user's trailing 3-month median, so the plan keeps their habits but scales them to fit.
- **Infeasible style:** if `room_b < 0` (for example, fixed needs alone exceed the needs target), the style is marked infeasible. The wizard then shows how far over it is ("Fixed needs are 63% of income; this style allows 50%") and offers the closest feasible preset. The user may still accept the style; the plan shows a negative Unassigned.
- **No history** (new user, manual income): limits start from the median spread in the demo seed profile, scaled to `room_b`.
- **Savings shortfall:** if goals + sinking < `savings% × I`, the gap appears as Unassigned with the label "Unassigned savings target".

---

## 6. Worked Example

| Line | Amount |
|:-----|-------:|
| Expected income (2 × $2,500 paychecks) | 5,000 |
| Fixed: rent 1,600 · car 350 · utilities 180 · insurance 140 · phone 60 · subscriptions 45 | −2,375 |
| Goals: emergency fund 400 · Roth IRA 300 | −700 |
| Sinking: car registration 30 · holidays 50 | −80 |
| **Flexible pool (P)** | **1,845** |
| Flexible limits: groceries 500 · dining 250 · shopping 200 · gas 150 · fun 100 · misc 100 | 1,300 |
| **Unassigned** | **545** |
| Day 12 of 30: flexible spent so far | 720 |
| **STS_month** = 1,845 − 720 | **1,125** |
| **STS_today** = 1,125 / 19 days | **≈ $59/day** |
| Pace: expected spending by day 12 = 1,845 × 12/30 = 738; actual 720 | on pace |

Plan lens (subscriptions and misc tagged `want`): Needs 2,980 (60%) · Wants 695 (14%) · Savings 780 (16%) · Unassigned 545 (11%).

---

## 7. Edge Cases (Tester must cover)

| Case | Rule |
|:-----|:-----|
| Credit card purchase, then card payment | Purchase counts as spending; the payment is a `transfer` (no double count) |
| Refund | Negative spending in the original category |
| Pending → posted (amount changes) | Pending counts toward spending; the posted transaction replaces it by aggregator ID |
| Paycheck arrives on the last day of the prior month | User setting "count income received in last N days toward next month" (default N = 0) |
| User onboards mid-month | Current month uses actuals to date plus the wizard plan; no rollover into the first month |
| Category kind changed mid-month | Applies to the whole month; recalculate |
| Month boundary | Uses the user's IANA time zone |
| Multiple currencies | Out of scope for MVP (USD only) |

---

## 8. Out of Scope (MVP) → V2

- Zero-based mode (assign every dollar until Unassigned = 0)
- 60-day cash-flow forecast (projected daily balance from recurring items)
- What-if scenarios ("What if I cut dining by $100?")
- Split transactions
