---
id: EVO-007
title: "Contract Clarifications — Login Status Casing, Net-Worth History Defaults"
type: proposal
status: APPROVED
approved_by: human (2026-12-12)
owner: architect
agents: [architect, coder]
tags: [evolution, contract, api]
related: [CON-001, CON-002, SPR-002-BE, SPR-003-BE]
created: 2026-12-12
updated: 2026-12-12
version: 0.1.0
---

> **BLUF:** Two small contract fixes found in Sprints 2 and 3. Both only make the text match what is already built or what the code must decide. No behavior the Human has not already accepted changes.

# EVO-007: Contract Clarifications

## Item 1: Login status values are camelCase (CON-001 §2.3)

- **Problem:** CON-001 shows `"signed_in"` and `"mfa_required"`. The API, `openapi.json`, CON-002 and the frontend all use `signedIn` and `mfaRequired`. Found by the backend agent in SPR-002-BE and confirmed by the A-027 E2E suite.
- **Proposal:** change the examples in CON-001 §2.3 to `signedIn` and `mfaRequired` (also `/api/auth/demo`). CON-001 → v1.0.2.

## Item 2: `net-worth/history` defaults (CON-002 §4)

- **Problem:** the contract does not say what happens when `from`, `to` or `interval` is omitted.
- **Proposal:** `to` = today in the user's time zone; `from` = `to` minus one year; `interval` = `day`. Respond `422` if `from` is after `to` or the span exceeds 5 years. CON-002 → v1.0.2. Implemented by SPR-003-BE T-041.

## Decision

Human approved both items 2026-12-12. Applied: CON-001 v1.0.2 (§2.3 casing), CON-002 v1.0.2 (§4 defaults).
