---
id: EVO-008
title: "Clarifications — Plaid CSP Hosts, account-deleted Notice, Meter Tints"
type: proposal
status: APPROVED
approved_by: human (2026-12-12)
owner: architect
agents: [architect, coder]
tags: [evolution, contract, security, frontend]
related: [CON-001, BLU-004, SPR-003-FE, SPR-003-ARCH]
created: 2026-12-12
updated: 2026-12-12
version: 0.1.0
---

> **BLUF:** Three small text changes so the approved documents match what Sprint 3 built and verified. One of them (Item 1) makes the Content Security Policy stricter.

# EVO-008: Clarifications

## Item 1: Narrow the Plaid `connect-src` (CON-001 §5)

- **Found by:** A-028, a real-browser run of Plaid Link in Sandbox against the enforced CSP (PR #27).
- **Change:** `connect-src 'self' https://*.plaid.com` becomes `connect-src 'self' https://production.plaid.com https://sandbox.plaid.com`. `script-src` and `frame-src` stay `https://cdn.plaid.com`.
- **Why:** these are the hosts Plaid's docs name, the full link and first sync worked under them, and a wildcard is wider than needed. The parent page makes no other Plaid requests.
- **Docs:** CON-001 → v1.0.3.

## Item 2: `account-deleted` session notice (BLU-004 §4.2)

- **Change:** add `account-deleted` to the session-notice states. After an account is deleted the user lands on `/` (not the sign-in page) with a short confirmation.
- **Docs:** BLU-004 → v1.2.1 (additive).

## Item 3: `Meter` uses slot-1 tints (BLU-004 §7)

- **Change:** the sequential ramp's dark end (`#0e3d7e`) fails 3:1 against the dark surface, so `Meter` fill and track use tints of categorical slot 1 in both themes.
- **Docs:** BLU-004 → v1.2.1.

## Decision

Human approved all items 2026-12-12. Applied: CON-001 v1.0.3, BLU-004 v1.2.1.
