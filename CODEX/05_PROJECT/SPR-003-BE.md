---
id: SPR-003-BE
title: "Connections, Accounts & Net Worth — Plaid Sandbox"
type: how-to
status: CLOSED
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, backend]
related: [BCK-001, AGT-002-BE, CON-001, CON-002, BLU-002, BLU-003, RES-001, GOV-008]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-003-BE links Plaid Sandbox institutions end to end: envelope-encrypted tokens, the provider abstraction, connections API with idempotent exchange, cursor-based sync, verified webhooks, accounts and net worth with daily snapshots, and account deletion. 8 tasks (T-035…T-042) for the Backend Developer (AGT-002-BE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-003-BE: Connections, Accounts & Net Worth — Plaid Sandbox

**Phase:** 3 — Connections, Accounts & Net Worth
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Backend Developer (AGT-002-BE)
**Dependencies:** SPR-002-BE CLOSED; Plaid Sandbox keys available (A-014)
**Contracts:** CON-001 §8 (idempotency) · CON-002 §2 (`DELETE /me`), §3, §4, §12
**Sprint branch:** `feature/SPR-003-BE-connections`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | XML doc comments on all public types/members; `backend/README.md` updated for any new setup step |
| **GOV-002** | AGT-002-BE §7 test matrix for every new file; coverage gates Domain ≥ 95% line+branch, overall ≥ 80%; cross-user 404 test per new route |
| **GOV-003** | v3.0.0 §9 (C#) + §15–§19; PR completes the §20 checklist; Mapperly only; `TimeProvider` only. **Sprint focus:** **SECURITY-CRITICAL sprint**: crypto, provider, webhooks, deletion reviewed by Architect + Human (A-030). Provider tokens never logged or returned |
| **GOV-004** | All errors as RFC 9457 via the global handler with CON-001 §3.2 / CON-002 codes; no try/catch in controllers |
| **GOV-005** | Branch `feature/SPR-003-BE-connections`. Commits `feat(SPR-003-BE): T-XXX …`. One PR per sprint + early contract-stub PR (EVO-002 item 3) |
| **GOV-006** | Serilog structured templates with `TraceId`/`UserId` (GUID); never secrets, tokens, passwords, or full account numbers |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; contract gaps → `EVO-` |
| **GOV-008** | Secrets only via user-secrets (dev) / Key Vault (prod); jobs are CLI commands, never in-process timers. **Sprint focus:** Plaid **Sandbox only**. Production keys don't exist yet; `realLinking` path is built but disabled until SPR-008 |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0` |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Backend Developer Tasks

### T-035: Contract stubs: connections, accounts, webhooks, delete account
- **Backlog:** CON-002 §2–§4, §12
- **Branch:** `feature/SPR-003-BE-stubs` (early contract-stub PR)
- **Dependencies:** SPR-002-BE
- **Contracts:** CON-002 §2, §3, §4, §12
- **Blueprints:** —
- **Deliverable:**
  - DTOs + 501 controllers for this sprint's routes; regenerated `openapi.json`
  - Merged as an early **contract-stub PR** after Architect parity check (EVO-002 item 3) so the paired FE sprint can run `gen:api` on day one
- **Acceptance criteria:**
  - Architect parity check against CON-002
- **Status:** [x] Done, awaiting Architect parity check and merge

### T-036: Envelope encryption
- **Backlog:** B-018
- **Branch:** `feature/SPR-003-BE-connections`
- **Dependencies:** SPR-002-BE
- **Contracts:** —
- **Blueprints:** BLU-003 §5; GOV-008 §9
- **Deliverable:**
  - `EnvelopeEncryptor`: AES-256-GCM per record with a random data key; data key wrapped by `IKeyWrapper`
  - `LocalDevKeyWrapper` (user-secrets KEK) and `KeyVaultKeyWrapper` (Managed Identity); `key_version` stored for rotation
- **Acceptance criteria:**
  - FsCheck round-trip property; tampered ciphertext, nonce, or wrapped key → failure
  - Log-capture test: plaintext token never appears in any log output
- **Status:** [x] Done (awaiting Architect audit)

### T-037: Provider abstraction + Plaid Sandbox adapter
- **Backlog:** B-019
- **Branch:** `feature/SPR-003-BE-connections`
- **Dependencies:** T-036
- **Contracts:** CON-002 §3
- **Blueprints:** BLU-003 §5; RES-001
- **Deliverable:**
  - `IAccountProvider` (CreateLinkSession, CompleteLink, Sync, GetHoldings, Revoke) + `FakeAccountProvider` for tests
  - `PlaidProvider` via `Going.Plaid` with resilience pipeline; **amount sign flip** in `PlaidMapper` (inflow +, outflow −)
  - Duplicate-Item guard per BLU-002 unique indexes → `409 duplicate_connection`
- **Acceptance criteria:**
  - Mapper unit tests prove the sign flip for debits, credits, refunds, and credit-card payments
  - `Plaid:Sandbox:*` options become required and validated on start (EVO-004)
  - Optional nightly live Sandbox round trip (link → sync → remove) runs with CI secrets
- **Status:** [x] Done (awaiting Architect audit)

### T-038: Connections API
- **Backlog:** B-020
- **Branch:** `feature/SPR-003-BE-connections`
- **Dependencies:** T-037
- **Contracts:** CON-001 §8; CON-002 §3
- **Blueprints:** BLU-003 §5; EVO-002 item 1
- **Deliverable:**
  - List, `link-token` (`realLinking` + MFA required for `production`), `exchange` with `Idempotency-Key` (`idempotency_keys`), `sync` (6/h/user), `reconnected`, `DELETE` (`keepHistory` | `deleteData`, revokes at provider)
- **Acceptance criteria:**
  - Replay with the same key → original 201 body; same key + different body → 422; concurrent replay → 409
  - Non-allowlisted user requesting `production` → 403 Problem
- **Status:** [x] Done (awaiting Architect audit)

### T-039: Sync pipeline
- **Backlog:** B-021
- **Branch:** `feature/SPR-003-BE-connections`
- **Dependencies:** T-038
- **Contracts:** CON-002 §3
- **Blueprints:** BLU-003 §5
- **Deliverable:**
  - Per-connection advisory lock; Plaid `/transactions/sync` cursor loop (added / modified / removed); pending→posted linking
  - Account and balance upsert; `ITEM_LOGIN_REQUIRED` → `reauth_required`; cursor persisted only after commit
  - Post-sync hook interface for categorization (no-op until SPR-004)
- **Acceptance criteria:**
  - Replaying the same page twice → no duplicate rows (idempotency)
  - Removed transactions are deleted; pending replaced by posted without double counting
  - A `user`-categorized transaction is never overwritten by sync
- **Status:** [x] Done (awaiting Architect audit)

### T-040: Plaid webhooks
- **Backlog:** B-022
- **Branch:** `feature/SPR-003-BE-connections`
- **Dependencies:** T-039
- **Contracts:** CON-002 §12
- **Blueprints:** BLU-003 §5
- **Deliverable:**
  - `POST /api/webhooks/plaid`: `Plaid-Verification` JWT (ES256, key cache, `iat` freshness, body SHA-256) verified; antiforgery exempt
  - `webhook_events` dedupe; async idempotent processing per BLU-003 §5
- **Acceptance criteria:**
  - Invalid/stale/forged JWT → 401 and nothing stored
  - Duplicate delivery processed once
- **Status:** [x] Done (awaiting Architect audit)

### T-041: Accounts, net worth, sync + snapshot jobs
- **Backlog:** B-023
- **Branch:** `feature/SPR-003-BE-connections`
- **Dependencies:** T-039
- **Contracts:** CON-002 §4
- **Blueprints:** BLU-003 §8; PRJ-001 §5.4
- **Deliverable:**
  - `GET/PATCH /accounts`, `GET /net-worth`, `GET /net-worth/history` (day/week/month, ≤ 5 y)
  - Jobs `sync-connections` (active, > 6 h since last sync) and `snapshot-balances` (one row per account per user-local date, upsert)
- **Acceptance criteria:**
  - Liabilities subtract; `includeInNetWorth=false` excluded; hidden accounts excluded from list unless requested
  - Both jobs idempotent (run twice → same state)
- **Status:** [x] Done (awaiting Architect audit)

### T-042: Account deletion
- **Backlog:** B-024
- **Branch:** `feature/SPR-003-BE-connections`
- **Dependencies:** T-038
- **Contracts:** CON-002 §2 `DELETE /me`
- **Blueprints:** BLU-002 cascades
- **Deliverable:**
  - `DELETE /me` (`notDemo`): password (+ MFA code if enabled), revoke all provider connections, cascade delete, end session, audit (retained per policy)
- **Acceptance criteria:**
  - After deletion, no user-owned row remains (test over every user-owned table)
  - Provider revoke failure is logged and does not block deletion (token still destroyed)
- **Status:** [x] Done (awaiting Architect audit)

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-035 | BE | [x] | `feature/SPR-003-BE-stubs` | [ ] |
| T-036 | BE | [x] | `feature/SPR-003-BE-connections` | [ ] |
| T-037 | BE | [x] | `feature/SPR-003-BE-connections` | [ ] |
| T-038 | BE | [x] | `feature/SPR-003-BE-connections` | [ ] |
| T-039 | BE | [x] | `feature/SPR-003-BE-connections` | [ ] |
| T-040 | BE | [x] | `feature/SPR-003-BE-connections` | [ ] |
| T-041 | BE | [x] | `feature/SPR-003-BE-connections` | [ ] |
| T-042 | BE | [x] | `feature/SPR-003-BE-connections` | [ ] |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| 1 | EVO-002 approval (idempotency table, allowlist, PR rule, carry recalculation) | Architect | EVO-002 | Resolved 2026-12-09 |
| 2 | Clarification (no contract change yet): `GET /api/net-worth/history` leaves `from`/`to`/`interval` unspecified. Implemented defaults: `to` = today in the user's time zone, `from` = `to` minus 1 year, `interval` = `day`; 422 if `from` > `to` or span > 5 years. Architect to fold into a CON-002 EVO | BE | pending Architect EVO | Open, decided by Architect |
| 3 | Note: `merchant_key` is left null on synced transactions until SPR-004 (categorization). | BE | n/a | Informational |
| 4 | Decision: sync work runs in-process (channel + `SyncWorker`) as the owner via `JobUserContext`; `HttpCurrentUser` falls back to `JobUserContext` when there is no HTTP context (SECURITY-CRITICAL, needs review). | BE | n/a | Informational |
| 5 | Decision: cross-user lookups (`IConnectionDirectory` for webhooks, `IUserTimeZones`) use parameterized raw SQL because the `IgnoreQueryFilters` allowlist is empty. | BE | n/a | Informational |
| 6 | Note: account deletion nulls `AttemptedEmail` on audit rows that still have a user id. Rows with a null user id and a retained email are hidden by the query filter and are not scrubbed. | BE | n/a | Informational |
| 7 | Decision: week/month net-worth history takes the newest snapshot per account per bucket, with no forward fill. The webhook dedupe key is `{bodyHash}:{iat}`. No post-sync balance snapshot was added; only the daily job writes snapshots. | BE | n/a | Informational |

---

## Sprint Completion Criteria

- [ ] All tasks pass acceptance criteria
- [ ] All GOV compliance checks pass (Architect audit)
- [ ] All checks pass: `dotnet build backend/Headroom.sln -warnaserror && dotnet test backend/Headroom.sln && dotnet format backend/Headroom.sln --verify-no-changes`
- [ ] CI green on the sprint PR
- [ ] `backend/openapi.json` regenerated and matches CON-002 for this sprint's routes
- [ ] Architect audit complete (VER-001 checklist)
- [ ] No open `DEF-` reports against this sprint

---

## Audit Notes (Architect)

**Audit date:** 2026-12-12   **PR:** #25
**Sections:** P ✅  C ✅  Q ✅  T ✅  E/L/I ✅  A ✅ (stubs merged earlier; contract parity PASS)

**Evidence reviewed**
- **CI:** all six checks green after two fixes (CA2026 in a test; E2E needed placeholder Plaid options).
- **Tests:** Architecture 11, Domain 44, Application 114, Api 138; Domain coverage 98.6% line / 96.4% branch. The agent did not re-run coverage after T-042.
- **Packages:** `Going.Plaid`, `Azure.Identity`, `Azure.Security.KeyVault.Keys` are on the BLU-003 §12 allowlist. No analyzer suppressions added. No CON/BLU/GOV edits.

**SECURITY-CRITICAL code read by the Architect:** `EnvelopeEncryptor`, `KeyVaultKeyWrapper`, `PlaidWebhookVerifier`, `WebhookService`, `WebhooksController`, `ConnectionService`, `ConnectionDirectory`, `AccountDeletionService`, `HttpCurrentUser`.
- AES-256-GCM with a fresh data key and nonce per secret; connection id as associated data; keys zeroed; only the key version is logged; Key Vault wraps with RSA-OAEP-256.
- Webhook: ES256 only, signature before claims, ±5 min `iat`, constant-time body hash, bounded key fetches and cache, bounded body read, only an allowlisted payload subset stored.
- Connections: duplicate guard before the token exchange and again on a unique-violation race (surplus item revoked); production gate checks flag and MFA on every call; credential never returned or logged.
- Deletion: password (+ TOTP), lockout accounting, demo refused, revoke then delete, audit email scrubbed.
- Raw SQL: one parameterized SELECT returning two ids.

**Findings (advisory, none blocking; tracked in SPR-008-BE T-094)**
1. A failed Plaid revoke on disconnect still wipes the stored credential, which orphans a live Plaid item. Add a retry queue.
2. Audit rows with no user keep their email until the 13-month purge.
3. Junk key ids can use the 10/min key-fetch budget and delay a legitimate uncached key (Plaid retries; cached keys last 6 h).
4. `IUserTimeZones` is a second cross-user raw-SQL port; keep it on the review list.

**Unverified:** Key Vault wrapper against a real vault (first deploy); real Plaid webhooks (A-029); production Plaid.

**SECURITY-CRITICAL files reviewed by Human:** done 2026-12-12 (approved)
**Verdict:** PASS (merged)
**Deploy approved:** N/A
