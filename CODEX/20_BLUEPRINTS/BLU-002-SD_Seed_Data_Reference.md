---
id: BLU-002-SD
title: "Seed Data Reference — Headroom"
type: reference
status: APPROVED
owner: architect
agents: [developer]
tags: [architecture, database, seed-data]
related: [BLU-002, BLU-005]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** These system rows must exist before Headroom can run:
> - 7 budget styles
> - 47 category templates (14 groups, 33 leaves)
> - the Plaid category mapping
> - the `admin` role
>
> Seed rows are applied by EF Core migrations (`HasData`). Per-user data (categories copied from templates, budget profile, demo data) is created by application code and never by migrations.

# Seed Data Reference

---

## 1. When to Use This Document

- Writing the initial migration and `HasData` configuration
- Writing `CategoryProvisioner` (sign-up) and `DemoSeeder` (demo reset)
- Verifying a freshly provisioned environment (§5)

---

## 2. Required Seed Data Sets

### 2.1 `budget_styles` (BLU-005 §4.1)

```sql
INSERT INTO budget_styles (id, code, name, description, needs_pct, wants_pct, savings_pct, is_default, sort_order) VALUES
 (1, 'relaxed',    'Relaxed',             'Build the habit before squeezing.',                          55, 35, 10, false, 1),
 (2, 'balanced',   'Balanced',            'The classic 50/30/20 rule.',                                 50, 30, 20, true,  2),
 (3, 'high_col',   'High cost of living', 'Housing takes a large share; protect savings by trimming wants.', 60, 20, 20, false, 3),
 (4, 'saver',      'Saver',               'Build a down payment or emergency fund faster.',             50, 20, 30, false, 4),
 (5, 'debt',       'Debt crusher',        'Savings includes extra principal above minimum payments.',   50, 15, 35, false, 5),
 (6, 'aggressive', 'Aggressive (FIRE)',   'Maximum savings rate; requires low fixed costs.',            45, 10, 45, false, 6)
ON CONFLICT (id) DO NOTHING;
```

"Custom" is not a row. It is represented by `budget_profiles.budget_style_id = NULL`. Six rows plus Custom gives the seven presets in BLU-005.

### 2.2 `category_templates`

Groups have `kind` and `bucket` NULL. Leaves have `kind`, and `bucket` unless the kind is `income` or `transfer`.

| Group (`code`) | Leaf `code` | Name | kind | bucket |
|:---------------|:------------|:-----|:-----|:-------|
| `income` | `income.paycheck` | Paycheck | income | — |
| | `income.interest_dividends` | Interest & Dividends | income | — |
| | `income.other` | Other Income | income | — |
| `housing` | `housing.rent_mortgage` | Rent & Mortgage | fixed | need |
| | `housing.maintenance` | Home Maintenance | flexible | need |
| `utilities` | `utilities.electric_gas` | Electric & Gas | fixed | need |
| | `utilities.water` | Water & Trash | fixed | need |
| | `utilities.internet` | Internet & Cable | fixed | need |
| | `utilities.phone` | Phone | fixed | need |
| `food` | `food.groceries` | Groceries | flexible | need |
| | `food.restaurants` | Restaurants | flexible | want |
| | `food.coffee_fast_food` | Coffee & Fast Food | flexible | want |
| `transport` | `transport.fuel` | Gas & Fuel | flexible | need |
| | `transport.transit_rideshare` | Transit & Rideshare | flexible | need |
| | `transport.car_payment` | Car Payment | fixed | need |
| | `transport.auto_maintenance` | Auto Maintenance | flexible | need |
| | `transport.parking_tolls` | Parking & Tolls | flexible | need |
| `insurance` | `insurance.all` | Insurance | fixed | need |
| `health` | `health.medical` | Medical & Pharmacy | flexible | need |
| | `health.fitness` | Fitness | fixed | want |
| `debt` | `debt.loan_payment` | Loan Payments | fixed | need |
| `personal` | `personal.shopping` | Shopping | flexible | want |
| | `personal.clothing` | Clothing | flexible | want |
| | `personal.care` | Personal Care | flexible | want |
| `fun` | `fun.entertainment` | Entertainment | flexible | want |
| | `fun.subscriptions` | Subscriptions & Streaming | fixed | want |
| | `fun.travel` | Travel | flexible | want |
| `giving` | `giving.gifts_donations` | Gifts & Donations | flexible | want |
| `financial` | `financial.fees` | Bank Fees | flexible | need |
| | `financial.taxes` | Taxes | flexible | need |
| `transfers` | `transfers.credit_card_payment` | Credit Card Payment | transfer | — |
| | `transfers.internal` | Account Transfer | transfer | — |
| `uncategorized` | `uncategorized.other` | Uncategorized | flexible | want |

The `debt` group holds Loan Payments. Credit card payments are transfers, because the purchases were already counted (BLU-005 §7).

```sql
INSERT INTO category_templates (code, parent_code, name, kind, bucket, sort_order) VALUES
 ('income',NULL,'Income',NULL,NULL,1),
 ('income.paycheck','income','Paycheck','income',NULL,1),
 ('income.interest_dividends','income','Interest & Dividends','income',NULL,2),
 ('income.other','income','Other Income','income',NULL,3),
 ('housing',NULL,'Housing',NULL,NULL,2),
 ('housing.rent_mortgage','housing','Rent & Mortgage','fixed','need',1),
 ('housing.maintenance','housing','Home Maintenance','flexible','need',2),
 ('utilities',NULL,'Utilities',NULL,NULL,3),
 ('utilities.electric_gas','utilities','Electric & Gas','fixed','need',1),
 ('utilities.water','utilities','Water & Trash','fixed','need',2),
 ('utilities.internet','utilities','Internet & Cable','fixed','need',3),
 ('utilities.phone','utilities','Phone','fixed','need',4),
 ('food',NULL,'Food',NULL,NULL,4),
 ('food.groceries','food','Groceries','flexible','need',1),
 ('food.restaurants','food','Restaurants','flexible','want',2),
 ('food.coffee_fast_food','food','Coffee & Fast Food','flexible','want',3),
 ('transport',NULL,'Transportation',NULL,NULL,5),
 ('transport.fuel','transport','Gas & Fuel','flexible','need',1),
 ('transport.transit_rideshare','transport','Transit & Rideshare','flexible','need',2),
 ('transport.car_payment','transport','Car Payment','fixed','need',3),
 ('transport.auto_maintenance','transport','Auto Maintenance','flexible','need',4),
 ('transport.parking_tolls','transport','Parking & Tolls','flexible','need',5),
 ('insurance',NULL,'Insurance',NULL,NULL,6),
 ('insurance.all','insurance','Insurance','fixed','need',1),
 ('health',NULL,'Health',NULL,NULL,7),
 ('health.medical','health','Medical & Pharmacy','flexible','need',1),
 ('health.fitness','health','Fitness','fixed','want',2),
 ('debt',NULL,'Debt',NULL,NULL,8),
 ('debt.loan_payment','debt','Loan Payments','fixed','need',1),
 ('personal',NULL,'Personal',NULL,NULL,9),
 ('personal.shopping','personal','Shopping','flexible','want',1),
 ('personal.clothing','personal','Clothing','flexible','want',2),
 ('personal.care','personal','Personal Care','flexible','want',3),
 ('fun',NULL,'Fun',NULL,NULL,10),
 ('fun.entertainment','fun','Entertainment','flexible','want',1),
 ('fun.subscriptions','fun','Subscriptions & Streaming','fixed','want',2),
 ('fun.travel','fun','Travel','flexible','want',3),
 ('giving',NULL,'Giving',NULL,NULL,11),
 ('giving.gifts_donations','giving','Gifts & Donations','flexible','want',1),
 ('financial',NULL,'Financial',NULL,NULL,12),
 ('financial.fees','financial','Bank Fees','flexible','need',1),
 ('financial.taxes','financial','Taxes','flexible','need',2),
 ('transfers',NULL,'Transfers',NULL,NULL,13),
 ('transfers.credit_card_payment','transfers','Credit Card Payment','transfer',NULL,1),
 ('transfers.internal','transfers','Account Transfer','transfer',NULL,2),
 ('uncategorized',NULL,'Uncategorized',NULL,NULL,14),
 ('uncategorized.other','uncategorized','Uncategorized','flexible','want',1)
ON CONFLICT (code) DO NOTHING;
```

Total: 14 groups + 33 leaves = 47 rows.

### 2.3 `provider_category_map` (Plaid Personal Finance Category)

Lookup order: the **detailed** code first, then the **primary** code, then `uncategorized.other`.

> [!IMPORTANT]
> The Developer must validate every code below against Plaid's published PFC taxonomy CSV (plaid.com/documents/transactions-personal-finance-category-taxonomy.csv). A code that doesn't exist is a seed defect. Report it through a DEF; do not silently drop it.

| Plaid code | Level | → template_code |
|:-----------|:------|:----------------|
| `INCOME` | primary | `income.other` |
| `INCOME_WAGES` | detailed | `income.paycheck` |
| `INCOME_DIVIDENDS` | detailed | `income.interest_dividends` |
| `INCOME_INTEREST_EARNED` | detailed | `income.interest_dividends` |
| `TRANSFER_IN` | primary | `transfers.internal` |
| `TRANSFER_OUT` | primary | `transfers.internal` |
| `LOAN_PAYMENTS` | primary | `debt.loan_payment` |
| `LOAN_PAYMENTS_CREDIT_CARD_PAYMENT` | detailed | `transfers.credit_card_payment` |
| `LOAN_PAYMENTS_CAR_PAYMENT` | detailed | `transport.car_payment` |
| `LOAN_PAYMENTS_MORTGAGE_PAYMENT` | detailed | `housing.rent_mortgage` |
| `BANK_FEES` | primary | `financial.fees` |
| `ENTERTAINMENT` | primary | `fun.entertainment` |
| `ENTERTAINMENT_TV_AND_MOVIES` | detailed | `fun.subscriptions` |
| `FOOD_AND_DRINK` | primary | `food.restaurants` |
| `FOOD_AND_DRINK_GROCERIES` | detailed | `food.groceries` |
| `FOOD_AND_DRINK_FAST_FOOD` | detailed | `food.coffee_fast_food` |
| `FOOD_AND_DRINK_COFFEE` | detailed | `food.coffee_fast_food` |
| `GENERAL_MERCHANDISE` | primary | `personal.shopping` |
| `GENERAL_MERCHANDISE_CLOTHING_AND_ACCESSORIES` | detailed | `personal.clothing` |
| `HOME_IMPROVEMENT` | primary | `housing.maintenance` |
| `MEDICAL` | primary | `health.medical` |
| `PERSONAL_CARE` | primary | `personal.care` |
| `PERSONAL_CARE_GYMS_AND_FITNESS_CENTERS` | detailed | `health.fitness` |
| `GENERAL_SERVICES` | primary | `uncategorized.other` |
| `GENERAL_SERVICES_INSURANCE` | detailed | `insurance.all` |
| `GOVERNMENT_AND_NON_PROFIT` | primary | `giving.gifts_donations` |
| `GOVERNMENT_AND_NON_PROFIT_TAX_PAYMENT` | detailed | `financial.taxes` |
| `TRANSPORTATION` | primary | `transport.transit_rideshare` |
| `TRANSPORTATION_GAS` | detailed | `transport.fuel` |
| `TRANSPORTATION_PARKING` | detailed | `transport.parking_tolls` |
| `TRANSPORTATION_TOLLS` | detailed | `transport.parking_tolls` |
| `TRAVEL` | primary | `fun.travel` |
| `RENT_AND_UTILITIES` | primary | `utilities.electric_gas` |
| `RENT_AND_UTILITIES_RENT` | detailed | `housing.rent_mortgage` |
| `RENT_AND_UTILITIES_GAS_AND_ELECTRICITY` | detailed | `utilities.electric_gas` |
| `RENT_AND_UTILITIES_WATER` | detailed | `utilities.water` |
| `RENT_AND_UTILITIES_SEWAGE_AND_WASTE_MANAGEMENT` | detailed | `utilities.water` |
| `RENT_AND_UTILITIES_INTERNET_AND_CABLE` | detailed | `utilities.internet` |
| `RENT_AND_UTILITIES_TELEPHONE` | detailed | `utilities.phone` |

All rows use `provider = 'plaid'`. The SQL follows the same `INSERT … ON CONFLICT DO NOTHING` pattern; the Developer generates it from this table.

### 2.4 Identity Roles

| Role | Purpose |
|:-----|:--------|
| `admin` | Can toggle `users.real_linking_enabled` and view job runs. Assigned to the owner by a one-time CLI command (`Headroom.Jobs grant-admin <email>`), never through the API |

---

## 3. Seeding Order

```
1. budget_styles, category_templates (groups before leaves), roles
2. provider_category_map              (needs category_templates)
3. Per-user at sign-up: budget_profiles → categories (groups, then leaves)
```

---

## 4. Demo Data Profile (`DemoSeeder`)

The demo user (`users.is_demo = true`, email `demo@headroom.local`, password login disabled; entered through `POST /api/auth/demo`) is rebuilt nightly. The data is deterministic: a fixed random seed, generated relative to "today", so dates always look current.

| Item | Spec |
|:-----|:-----|
| History | 24 months back to today |
| Connections | 1 Plaid **sandbox-style** fake connection (`environment = 'sandbox'`, credential = encrypted dummy value; never synced) |
| Accounts | Checking ($3–6k), High-yield savings ($8k → $14k over 24 months), Credit card A, Credit card B, Auto loan ($18k → $9k), Brokerage ($22k → $31k with noise), 401(k) ($40k → $58k) |
| Income | Biweekly paycheck $2,310 net (+3% raise at month 12), quarterly dividends |
| Fixed | Rent $1,650, electric $90–180 seasonal, internet $70, phone $60, car $385, insurance $142, 4 subscriptions |
| Flexible | Groceries 6–9×/month; dining, coffee, fuel, shopping at realistic frequencies; December holiday spike; one summer trip per year |
| Profile | Style = Balanced; wizard completed; 2 goals (Emergency Fund linked to savings, Vacation via contributions); 1 sinking fund (car registration, annual); 3 rules; recurring items confirmed |
| Story | Month 10 overspends dining (rollover deficit visible); month 14 switches to Saver (visible in the 50/30/20 trend) |

---

## 5. Verification

```sql
SELECT 'budget_styles' t, COUNT(*) FROM budget_styles
UNION ALL SELECT 'category_templates', COUNT(*) FROM category_templates
UNION ALL SELECT 'category_template_leaves', COUNT(*) FROM category_templates WHERE parent_code IS NOT NULL
UNION ALL SELECT 'provider_category_map', COUNT(*) FROM provider_category_map
UNION ALL SELECT 'default_style', COUNT(*) FROM budget_styles WHERE is_default;
```

| t | count |
|:--|------:|
| budget_styles | 6 |
| category_templates | 47 |
| category_template_leaves | 33 |
| provider_category_map | 39 |
| default_style | 1 |
