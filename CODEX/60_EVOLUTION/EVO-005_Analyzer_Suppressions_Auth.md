---
id: EVO-005
title: "Two Analyzer Suppressions Required by the Auth Contract (S3330, S4790/CA5350)"
type: proposal
status: APPROVED
owner: architect
agents: [architect, coder]
tags: [evolution, security, coding, backend]
related: [CON-001, GOV-003, SPR-002-BE]
created: 2026-12-11
updated: 2026-12-11
version: 1.0.0
---

> **BLUF:** Two security analyzer rules conflict with behavior that CON-001 or an external protocol requires. The Architect approved one narrow suppression for each under GOV-003 §18.1. No blueprint or contract changes. Both sites are SECURITY-CRITICAL, so the Human reviews them before the SPR-002-BE merge.

# EVO-005: Auth Analyzer Suppressions

| # | Rule | Site | Why it is required | Why it is safe | Test that guards it |
|:--|:-----|:-----|:-------------------|:---------------|:--------------------|
| 1 | S3330 (cookie without HttpOnly) | The statement appending `XSRF-TOKEN` | CON-001 §2.2: the SPA must read the cookie to send `X-XSRF-TOKEN` | The value is an antiforgery token, not a session credential. The cookie is `Secure; SameSite=Strict`, and the session cookie stays HttpOnly | Asserts both cookies' attributes |
| 2 | S4790 / CA5350 (SHA-1) | The one hash computation in the breached-password checker | The Pwned Passwords range API is defined on SHA-1 (CON-001 §2.5) | Not used for password storage or signatures. Only a 5-character prefix leaves the process | Asserts the prefix-only request and fail-open behavior |

**Scope limits:** line- or method-level only, never `.editorconfig`, project-wide or file-wide. Any further suppression needs its own approval.

**Approval:** Architect, 2026-12-11. Human review happens with the SECURITY-CRITICAL files on the SPR-002-BE PR.
