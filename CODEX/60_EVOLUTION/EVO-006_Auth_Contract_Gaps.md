---
id: EVO-006
title: "Auth Contract Gaps — Resend-Confirmation Rate Limit, Middleware Order"
type: proposal
status: PROPOSED
owner: architect
agents: [architect, coder]
tags: [evolution, security, contract, api]
related: [CON-001, BLU-003, SPR-002-BE]
created: 2026-12-11
updated: 2026-12-11
version: 0.1.0
---

> **BLUF:** Found while checking the SPR-002-BE contract stubs. (1) CON-001 §6 leaves `resend-confirmation` off the strict `auth` rate limit, although it sends email to any address an anonymous caller supplies. (2) BLU-003 §1.2 lists the rate limiter before authentication, which makes per-user limits impossible.

# EVO-006: Auth Contract Gaps

## Item 1 — Add `/api/auth/resend-confirmation` to the `auth` policy (CON-001 §6)

- **Risk:** an anonymous caller could use it to flood someone's inbox and burn email quota.
- **Proposal:** add it to the `auth` row (10/min per IP). CON-001 → v1.0.1. SPR-002-BE T-021 applies the policy.

## Item 2 — Authentication runs before the rate limiter (BLU-003 §1.2)

- **Problem:** the `standard` and `sync` limits partition by user (CON-001 §6), so the user must be known first.
- **Already implemented** in the stub PR: `UseAuthentication` → `UseRateLimiter` → `UseAuthorization`. Anonymous auth routes are still limited by IP.
- **Proposal:** correct the order in BLU-003 §1.2.
