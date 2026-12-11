---
id: EVO-006
title: "Auth Contract Gaps — Resend-Confirmation Rate Limit, Middleware Order"
type: proposal
status: APPROVED
approved_by: human (2026-12-12)
owner: architect
agents: [architect, coder]
tags: [evolution, security, contract, api]
related: [CON-001, BLU-003, SPR-002-BE]
created: 2026-12-11
updated: 2026-12-12
version: 0.1.0
---

> **BLUF:** Found during SPR-002-BE. (1) CON-001 §6 leaves `resend-confirmation` off the strict `auth` rate limit, although it sends email to any address an anonymous caller supplies. (2) BLU-003 §1.2 lists the rate limiter before authentication, which makes per-user limits impossible. (3) The TOTP tolerance in CON-001 cannot be met with the authenticator it names.

# EVO-006: Auth Contract Gaps

## Item 1 — Add `/api/auth/resend-confirmation` to the `auth` policy (CON-001 §6)

- **Risk:** an anonymous caller could use it to flood someone's inbox and burn email quota.
- **Proposal:** add it to the `auth` row (10/min per IP). CON-001 → v1.0.1. SPR-002-BE T-021 applies the policy.

## Item 2 — Authentication runs before the rate limiter (BLU-003 §1.2)

- **Problem:** the `standard` and `sync` limits partition by user (CON-001 §6), so the user must be known first.
- **Already implemented** in the stub PR: `UseAuthentication` → `UseRateLimiter` → `UseAuthorization`. Anonymous auth routes are still limited by IP.
- **Proposal:** correct the order in BLU-003 §1.2.

## Item 3 — TOTP tolerance is ±2 steps, not ±1 (CON-001 §2.3)

- **Conflict:** the contract names the Identity authenticator *and* a ±1 step tolerance. Identity accepts ±2 (30 s steps) and does not make it configurable. Reported by the backend developer in SPR-002-BE.
- **Options:**
  - **(a) Recommended:** keep Identity and change the contract to ±2. Brute force stays bounded by lockout after 5 failures (MFA failures count) and the per-IP `auth` limit.
  - **(b)** Hand-write an RFC 6238 verifier to get ±1. This adds custom authentication code and another analyzer suppression for little gain.
- **Interim:** the code uses Identity's behavior, recorded as a deviation in SPR-002-BE Blockers.

## Decision (2026-12-12)

Human approved all items; item 3 option (a). Applied: CON-001 v1.0.1 (§2.3 ±2, §6 `auth` row), BLU-003 v1.2.1 (§1.2 order). SPR-002-BE T-021 applies the limiter to `resend-confirmation`.
