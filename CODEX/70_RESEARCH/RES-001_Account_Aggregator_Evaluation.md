---
id: RES-001
title: "Account Aggregator Evaluation — Plaid vs. SimpleFIN Bridge vs. Teller"
type: research
status: DRAFT
owner: architect
agents: [architect, developer]
tags: [research, integration, aggregation, cost]
related: [PRJ-001, BLU-003]
created: 2026-12-09
updated: 2026-12-09
version: 0.3.0
---

> **BLUF:** Use Plaid's free **Trial plan** for the owner's real accounts (10 Items, includes Transactions, Investments, Liabilities), and **Plaid Sandbox** for everyone else. Add a **SimpleFIN Bridge** adapter in V2 as a fallback and as a way for public users to link real bank accounts at their own cost (about $15/yr). Teller is rejected: production requires business verification (KYB).

# Account Aggregator Evaluation

Research date: 2026-12-09. Plaid's support center pages returned HTTP 403 to automated fetches; Plaid findings come from plaid.com/docs/account/billing and search summaries.

## 1. Plaid

| Topic | Finding | Confidence |
|:------|:--------|:-----------|
| Trial plan cost | Free | Verified (billing docs) |
| Trial Item cap | 10 Production Items. `/item/remove` does **not** free a slot. Duplicate links count. | Verified |
| Trial products | Assets, Auth, Balance, Identity, Investments (+Refresh), Liabilities, Transactions (+Refresh), Statements | Verified |
| Trial eligibility | New US/Canada teams created on or after 2026-04-15; not available if a Production request is pending or approved | Verified |
| Trial time limit | **Not stated** in any source read | Unknown; Human to check the Trial support article in a browser |
| Trial API-call cap | One third-party source claims 200 calls/product | Unverified |
| Trial → paid | One-way; cannot revert. Only products named on the Production request form are kept. | Verified |
| Pay-as-you-go contract | "No minimum spend, commitment, or usage cap." Governed by Plaid's agreement, accepted through the Dashboard Production request | Verified |
| Pay-as-you-go billing | Transactions, Investments, Liabilities = **monthly subscription per Item** while an access token exists, not pro-rated; Balance = per call; Auth/Identity = one-time per Item | Verified |
| Pay-as-you-go prices | Not published; shown in the Dashboard **before** submitting the request. Third-party claims ($0.25–$0.30/Item/month Transactions; "$500/month") conflict | Unverified |
| Business registration | Not stated as required. Pay-as-you-go is described as "Best for individuals and solo developers." | Likely not required; unconfirmed |

**Engineering implications**

- **Prevent duplicate Items:** check the institution before opening Link.
- **Re-authentication:** use Link *update mode*, never a new Item.
- **Development:** never test real linking in dev; use Sandbox.
- **Cost exposure:** remove unused Items to stop subscription fees if the account is upgraded.

## 2. SimpleFIN Bridge

| Topic | Finding |
|:------|:--------|
| Price (paid by each end user) | $1.50/month or $15/year + tax; up to 25 institutions and 25 apps |
| Developer requirements | No API key or approval. User creates a one-time Setup Token → app claims an Access URL |
| Rate limit | Built for daily updates; ≤ 24 requests/day. Exceeding the warning level can disable the token |
| History | 90 days per request; total depth varies by institution |
| Data | Balances, available balance, transactions with a pending flag. **No standard categories. No holdings/positions** in protocol v2.0.0-draft |
| Coverage | US and Canadian institutions |
| Terms | No restriction on commercial or multi-user apps found. Service is labelled beta. |

## 3. Teller

Free development environment with real data (100 enrollments). Production requires KYB (company, beneficial owners, business documents). Brokerage coverage not confirmed. **Rejected.**

## 4. Recommendation

The provider is chosen **per connection**, not by one global setting. Each linked institution records its provider. Admin configuration enables providers per environment and audience:

| Provider | Who can use it | Phase |
|:---------|:---------------|:------|
| Plaid Sandbox | Everyone (including the demo) | MVP |
| Plaid Trial (real) | Owner allowlist only | MVP |
| SimpleFIN Bridge | Any user with their own subscription | V2 |

## Sources

- https://plaid.com/docs/account/billing/
- https://plaid.com/pricing/
- https://support.plaid.com/hc/en-us/articles/39994173227159-What-is-the-Plaid-Trial-plan
- https://beta-bridge.simplefin.org/ , /info/developers , /info/terms
- https://www.simplefin.org/protocol.html
- https://teller.io/docs/guides/environments

## 5. Direct Brokerage APIs (added 2026-12-09)

| Brokerage | Official API for individuals? | Details | Fit |
|:----------|:------------------------------|:--------|:----|
| **Charles Schwab** | **Yes:** Trader API, Individual (developer.schwab.com) | Free. Register, request the Individual product, create an app with an HTTPS callback URL; review reportedly takes 1–3 business days. OAuth: access token ~30 min; **refresh token hard-expires every 7 days**, so the owner must re-log in weekly. Exposes accounts, balances, positions, and transactions. Own accounts only. | Good for the owner. Needs a "re-authorize Schwab" banner flow. Third-party sources only. |
| **Vanguard** | **No** public API for retail investors | Access only through aggregators (Plaid lists Vanguard with balance and investments support), or manual CSV/OFX download from Vanguard's site. Scraping projects exist but likely violate the terms of service and are **rejected**. | Aggregator or CSV import |
| **SnapTrade** (brokerage-only aggregator) | Personal tier free | Read-only holdings. Free plan is for "testing and personal use only"; the terms say 5 connections, marketing says 20 (conflict). Commercial use starts at a $100/month platform fee. Schwab and Vanguard coverage not confirmed. | Optional owner-only adapter if needed |

SimpleFIN investment data is undocumented in the protocol, but one integrator shows Fidelity balance and holdings. Vanguard and Schwab coverage on SimpleFIN is **unverified**; check by linking in the SimpleFIN dashboard.

## 6. Plan B: No Plaid Production

If the Human decides Plaid's Trial/Production is not worth the friction (see the r/fintech thread the Human raised; content not yet reviewed because Reddit blocks automated fetches):

| Need | Plan B source |
|:-----|:--------------|
| Demo and public sign-ups | **Plaid Sandbox**: free, needs no production approval, keeps the "Plaid integration" resume line |
| Owner's banks and cards | SimpleFIN Bridge ($15/yr) |
| Owner's Schwab | Schwab Trader API (weekly re-auth) or SimpleFIN |
| Owner's Vanguard | SimpleFIN if covered; otherwise CSV/OFX import (move CSV import from V2 to MVP) |

The `IAccountProvider` abstraction makes Plan A and Plan B the same code path; only the enabled adapters differ.

### Added Sources (§5–6)

- https://medium.com/@carstensavage/the-unofficial-guide-to-charles-schwabs-trader-apis-14c1f5bc1d57
- https://www.npmjs.com/package/@sudowealth/schwab-api
- https://apis.io/providers/vanguard-group/
- https://plaid.com/institutions/vanguard/
- https://docs.snaptrade.com/docs/personal-vs-commercial
- https://snaptrade.com/developer-terms-of-use
- https://github.fontlos.workers.dev/afadil/wealthfolio/issues/197

## 7. Primary Evidence: r/fintech Thread + Plaid Dashboard Screenshots (added 2026-12-09)

Source: Human-provided text and screenshots, `ReferenceDocuments/plaid-plans1-4.webp`. Reddit post `r/fintech/comments/1qmjhtj`. The poster's contract is dated **2026-01-29**.

### 7.1 Poster's experience

- The Production application asked for **business information, website URL, and logo**.
- The poster got **Limited Production** (free credits that do not renew). They were then approved for full Production by using **a corporation they had registered** and stating the use was personal.
- After approval, Plaid emailed **security issues to remediate within 6 months** to keep access.

**Interpretation:** this predates the **Trial plan** (teams created on or after 2026-04-15). The Trial plan replaced the credit-based Limited Production model with 10 free Items. Search summaries of Plaid's support pages say most Trial applications are auto-approved after **identity verification** (individual), with flagged ones reviewed in 2–3 business days. **Not verified first-hand** (403). The Human's own Trial application is the real test.

### 7.2 Plaid plans (dashboard screenshot)

| Plan | Term | API minimum | Platform support | Total commitment |
|:-----|:-----|:------------|:-----------------|:-----------------|
| **Pay As You Go** | Month-to-month | $0 | — | **None** |
| Growth $2,000 / $2,500 / $4,000 | 12 months | $0 / $500 / $2,000 | $2,000/mo | $2,000–4,000/mo |
| Custom | 12+ months | — | — | Contact sales |

The "$500/month" figure in third-party articles is the Growth $2,500 API minimum. It does not apply to Pay As You Go.

### 7.3 Pay As You Go rates (screenshots, as of early 2026)

| Product | Rate | Headroom use |
|:--------|:-----|:-------------|
| Transactions | **$0.30 per connected account/month** | Required |
| Recurring Transactions | $0.15 per account/month | **Not used**: Headroom detects recurring itself (BLU-005) |
| Transactions Refresh | $0.12 per call | Avoid; rely on webhooks and scheduled `/transactions/sync` |
| Investments Holdings | $0.18 per account/month | Required for brokerage |
| Investments Transactions | $0.35 per account/month | Optional (V3 investment detail) |
| Liabilities | $0.20 per account/month | Recommended (APR, minimum payment, due date) |
| Balance (real-time) | $0.10 per call | Avoid; use cached balances from `/accounts/get` (no charge listed) |
| Auth / Identity | $1.50 per initial call | Not used |

Billing is **per connected account**, not per institution.

### 7.4 Owner cost estimate (if upgraded beyond Trial)

Example: 2 depository + 3 credit cards + 1 loan + 3 investment accounts.

| Line | Calculation | $/mo |
|:-----|:------------|-----:|
| Transactions | 6 × 0.30 | 1.80 |
| Investments Holdings | 3 × 0.18 | 0.54 |
| Liabilities | 4 × 0.20 | 0.80 |
| **Total** | | **≈ $3.14** (≈ $4.19 with Investments Transactions) |

On the Trial plan these are **$0** within the 10-Item limit.

### 7.5 Security expectations to design for now

Plaid's post-approval security follow-up implies these will be checked. All are planned in the MVP:

- MFA on the app (TOTP moved to MVP)
- Encryption at rest for tokens (GOV-008 §9)
- Privacy policy and consent
- User data deletion, including `/item/remove`
- Least-privilege access and TLS everywhere
- Vulnerability scanning in CI (Dependabot / `dotnet list package --vulnerable`)
