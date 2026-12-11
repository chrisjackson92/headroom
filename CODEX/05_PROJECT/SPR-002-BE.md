---
id: SPR-002-BE
title: "Identity & Security — Auth, Lockout, MFA, Audit"
type: how-to
status: REVIEW
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, backend]
related: [BCK-001, AGT-002-BE, CON-001, CON-002, BLU-002, BLU-003]
created: 2026-12-09
updated: 2026-12-11
version: 1.0.0
---

> **BLUF:** Sprint SPR-002-BE delivers registration, email confirmation, cookie sessions with CSRF, progressive lockout, TOTP MFA, password reset, full login-attempt auditing, and profile/security routes. 9 tasks (T-018…T-026) for the Backend Developer (AGT-002-BE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-002-BE: Identity & Security — Auth, Lockout, MFA, Audit

**Phase:** 2 — Identity & Security
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Backend Developer (AGT-002-BE)
**Dependencies:** SPR-001-BE CLOSED
**Contracts:** CON-001 §2, §3, §6 · CON-002 §1 (except `demo`), §2 (except `DELETE /me`)
**Sprint branch:** `feature/SPR-002-BE-identity`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | XML doc comments on all public types/members; `backend/README.md` updated for any new setup step |
| **GOV-002** | AGT-002-BE §7 test matrix for every new file; coverage gates Domain ≥ 95% line+branch, overall ≥ 80%; cross-user 404 test per new route |
| **GOV-003** | v3.0.0 §9 (C#) + §15–§19; PR completes the §20 checklist; Mapperly only; `TimeProvider` only. **Sprint focus:** **SECURITY-CRITICAL sprint** (GOV-003 §15): every auth file is reviewed by Architect + Human (A-024) before merge |
| **GOV-004** | All errors as RFC 9457 via the global handler with CON-001 §3.2 / CON-002 codes; no try/catch in controllers |
| **GOV-005** | Branch `feature/SPR-002-BE-identity`. Commits `feat(SPR-002-BE): T-XXX …`. One PR per sprint + early contract-stub PR (EVO-002 item 3) |
| **GOV-006** | Serilog structured templates with `TraceId`/`UserId` (GUID); never secrets, tokens, passwords, or full account numbers. **Sprint focus:** Every auth attempt → `audit_events` (CON-001 §2.6); application logs carry user GUID only, never email/password/tokens |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; contract gaps → `EVO-` |
| **GOV-008** | Secrets only via user-secrets (dev) / Key Vault (prod); jobs are CLI commands, never in-process timers |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts, `GIT_TERMINAL_PROMPT=0` |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Backend Developer Tasks

### T-018: Contract stubs: auth + profile/security
- **Backlog:** CON-002 §1–§2
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** SPR-001-BE
- **Contracts:** CON-002 §1, §2
- **Blueprints:** BLU-003 §4.1
- **Deliverable:**
  - Request/response records and controllers for every §1/§2 route in this sprint, returning 501 Problem
  - Regenerated `openapi.json`
  - Merged as an early **contract-stub PR** after Architect parity check (EVO-002 item 3) so the paired FE sprint can run `gen:api` on day one
- **Acceptance criteria:**
  - Architect parity check: route, method, auth policy, DTO fields, and status codes match CON-002 exactly
- **Status:** [x] Done (contract-stub PR; awaiting Architect parity check)

### T-019: Identity foundation
- **Backlog:** B-010
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** Stub PR
- **Contracts:** CON-001 §2.1, §2.2
- **Blueprints:** BLU-003 §7
- **Deliverable:**
  - Identity on the BLU-002 `users` table (UUID v7) with Data Protection keys persisted in `data_protection_keys`
  - Cookie `__Host-hr_session`: HttpOnly, Secure, SameSite=Strict, 30-min sliding idle, 12-h absolute; 401/403 JSON, never redirects
  - Antiforgery: `GET /api/auth/csrf` issues `XSRF-TOKEN`; `X-XSRF-TOKEN` required on all unsafe methods (webhooks exempt)
  - `ICurrentUser`; policies `user`, `notDemo`, `realLinking`, `admin`
- **Acceptance criteria:**
  - Absolute timeout enforced even with continuous activity (FakeTimeProvider)
  - Unsafe request without/with wrong CSRF token → 400/403 Problem per CON-001 §2.2
  - Cookie attributes asserted in an HTTP test
- **Status:** [x] Done (verification in the PR description)

### T-020: Email sender
- **Backlog:** B-011
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** T-002
- **Contracts:** CON-001 §2.4, §2.5
- **Blueprints:** BLU-003 §10; GOV-008 A-2
- **Deliverable:**
  - `IEmailSender`; `SmtpEmailSender` (MailKit → Mailpit) and `AcsEmailSender` selected by `Email:Provider`
  - Templates (HTML + text): confirm email, password reset, lockout notice; links built from `App:PublicBaseUrl`
- **Acceptance criteria:**
  - Integration test sends through a Mailpit container and asserts the received message
  - Templates never include anything besides the single-use token link
- **Status:** [x] Done (verification in the PR description)

### T-021: Registration and email confirmation
- **Backlog:** B-012
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** T-019, T-020
- **Contracts:** CON-001 §2.5; CON-002 §1
- **Blueprints:** BLU-003 §7
- **Deliverable:**
  - `register` (202 always; no account enumeration), `confirm-email`, `resend-confirmation`
  - Password policy per CON-001 §2.5 + HIBP k-anonymity check (resilient client; behavior on HIBP outage per CON-001)
  - On confirmation: user's category set is **not** created yet (SPR-004 T-050)
- **Acceptance criteria:**
  - Registering an existing email returns the identical 202 response shape and timing class
  - Breached password → 422 with field error; HIBP request sends only the 5-char hash prefix (test)
- **Status:** [x] Done (verification in the PR description)

### T-022: Login, logout, me, progressive lockout
- **Backlog:** B-013
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** T-019, T-020
- **Contracts:** CON-001 §2.3, §2.4, §6; CON-002 §1
- **Blueprints:** BLU-003 §7
- **Deliverable:**
  - `login` (incl. 2FA-pending result), `logout`, `GET /auth/me`
  - Progressive lockout: 5 failures → 15 min, then 30 min, 1 h, 24 h (`lockout_count`, `last_lockout_at`, decay per CON-001 §2.4) + lockout email
  - `403 email_unconfirmed`; generic `401 invalid_credentials`; per-IP 10/min limiter
- **Acceptance criteria:**
  - **Lockout progression 15/30/60/1440 min** proven with FakeTimeProvider
  - Unknown email and wrong password produce indistinguishable responses
  - 11th request/min from one IP → 429
- **Status:** [x] Done (verification in the PR description)

### T-023: Password reset
- **Backlog:** B-014
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** T-020, T-022
- **Contracts:** CON-001 §2.5; CON-002 §1
- **Blueprints:** —
- **Deliverable:**
  - `forgot-password` (202 always) and `reset-password`; reset **clears lockout**; security stamp rotated (other sessions end)
- **Acceptance criteria:**
  - Token single-use and time-limited; reused/expired → `400 invalid_token`
  - Locked-out user can reset and then sign in immediately
- **Status:** [x] Done (verification in the PR description)

### T-024: TOTP MFA
- **Backlog:** B-015
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** T-022
- **Contracts:** CON-001 §2.3; CON-002 §1 `login/mfa`, §2 `mfa/*`
- **Blueprints:** BLU-003 §7
- **Deliverable:**
  - `mfa` status, `setup` (shared key + `otpauth://` URI), `enable` (returns recovery codes once), `disable`, `recovery-codes`
  - `POST /auth/login/mfa` with code **or** recovery code (exactly one)
  - `disable` → `409 conflict` when production connections exist
- **Acceptance criteria:**
  - Recovery codes stored hashed and single-use
  - MFA failures count toward lockout
  - Demo user receives 403 on all `notDemo` MFA routes
- **Status:** [x] Done (verification in the PR description)

### T-025: Security audit trail
- **Backlog:** B-016
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** T-022
- **Contracts:** CON-001 §2.6; CON-002 §2 `security-events`
- **Blueprints:** BLU-002 `audit_events`
- **Deliverable:**
  - Audit every login attempt (success, failure + reason, locked, MFA), registration, confirmation, reset, MFA change, password change, revoke-all
  - Raw client IP from trusted ForwardedHeaders only; `attempted_email` on failures; UA truncated
  - `GET /api/me/security-events` (keyset paging, own events only)
- **Acceptance criteria:**
  - Each auth flow test asserts the exact audit row written
  - A user never sees another user's events (404/empty per contract)
- **Status:** [x] Done (verification in the PR description)

### T-026: Profile and sessions
- **Backlog:** B-017
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** T-019
- **Contracts:** CON-002 §2
- **Blueprints:** —
- **Deliverable:**
  - `PATCH /me` (display name; IANA time zone validated), `change-password` (revokes other sessions), `sessions/revoke-all`
- **Acceptance criteria:**
  - Invalid time zone → 422 field error
  - After change-password, a second session's cookie is rejected
- **Status:** [x] Done (verification in the PR description)

### T-098: Sprint 1 follow-ups
- **Backlog:** EVO follow-up
- **Branch:** `feature/SPR-002-BE-identity`
- **Dependencies:** Stub PR
- **Contracts:** CON-002 §13
- **Blueprints:** BLU-002 §3.18; EVO-004
- **Deliverable:**
  - Migration adding `'skipped'` to the `job_runs.status` CHECK; skipped runs stored as `skipped`
  - Remove the `paths:` filters from `.github/workflows/backend.yml` so `build-test` can be a required check
  - Add `nuget` and `docker` entries to `.github/dependabot.yml`, and `npm` for `frontend/`
  - Add a Docker image build job (the full multi-stage `Dockerfile`) to CI
- **Acceptance criteria:**
  - Concurrent-run test asserts status `skipped`; migration Up/Down/Up passes
  - `build-test` runs on a PR that touches only `frontend/`
- **Status:** [x] Done (verification in the PR description)

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-018 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-019 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-020 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-021 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-022 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-023 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-024 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-025 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-026 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |
| T-098 | BE | [x] | `feature/SPR-002-BE-identity` | [ ] |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| 1 | EVO-002 approval (idempotency table, allowlist, PR rule, carry recalculation) | Architect | EVO-002 | Resolved 2026-12-09 |
| 2 | TOTP window: Identity's authenticator accepts ±2 steps, CON-001 §2.3 says ±1. A ±1 verifier needs a further SHA-1 suppression, which the Architect declined. Mitigation: failed second factors count toward lockout (tested). | AGT-002-BE | EVO-006 item 3 | Resolved 2026-12-12 (Human approved option a: keep Identity ±2) |
| 3 | SonarAnalyzer S3330 (readable `XSRF-TOKEN` cookie, CON-001 §2.2) and S4790/CA5350 (SHA-1 in the Pwned Passwords range protocol): two line-scoped suppressions with `REASON:` and `REF:` (`CsrfProtection.cs` `XsrfCookie.Issue`, `PwnedPasswordChecker.cs` `RangeHash`) | AGT-002-BE | EVO-005 | Resolved (approved by Architect) |
| 4 | `POST /api/auth/resend-confirmation` was not on the `auth` rate-limit policy, so it could be used to mail a victim. Now on `auth` (10/min/IP), tested. | AGT-002-BE | EVO-006 item 1 | Resolved 2026-12-12 |
| 5 | Authentication runs before the rate limiter (CON-001 §6 order vs BLU-003 §1.2) so limits can use the user ID | AGT-002-BE | EVO-006 item 2 | Resolved (accepted) |
| 6 | BLU-002 §3.17 has no event type for registration, confirmation or resend, so none is audited; "sign out everywhere" is stored as `logout` with `{"scope":"all_sessions"}` and a reset as `password_changed` with `{"via":"reset"}` | AGT-002-BE | contract question | Open |
| 7 | CON-001 writes `signed_in`, CON-002 `signedIn`; the camelCase CON-002 form is used. `GET /api/me/security-events` returns `eventType` in camelCase (`loginAttempt`). | AGT-002-BE | contract question | Open |
| 8 | A wrong code on `POST /api/me/mfa/recovery-codes` has no status in CON-002 §2: answered 422 on `code` (not in OpenAPI). Setup when enrolled is 409; enable when enrolled is 422; disable when not enrolled is 409. | AGT-002-BE | contract question | Open |
| 9 | `mfa/disable` is refused (409) while any production connection row exists, including a disconnected one (literal reading of CON-002 §2) | AGT-002-BE | contract question | Open |
| 10 | CON-001 §2.5 says templates contain only the token link, §2.4 requires time, IP and device in the lockout notice. Both followed; no user-supplied text appears in any mail. | AGT-002-BE | contract question | Open |
| 11 | Assumptions made: SPA link paths `/confirm-email?userId&token`, `/reset-password?email&token`, `/forgot-password`; reset link valid 1 h, confirmation link 24 h and single-use; new keys `Email:SmtpHost` and `Email:SmtpPort`; mail is queued in process and lost if the process is killed | AGT-002-BE | assumption | Open |
| 12 | SPR-002-FE T-029 expects a lockout retry window in the problem response; CON-001 §2.4 forbids revealing it, so the API sends none | AGT-002-BE | contract question | Open |
| 13 | T-098 acceptance "build-test runs on a frontend-only PR" follows from removing the `paths:` filters but can only be observed on GitHub | AGT-002-BE | unverified | Open |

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

**Audit date:** 2026-12-12   **PR:** #4   **Commit:** 324464c
**Sections:** P ✅  C ✅  Q ✅  T ✅  E/L/I ✅  U N/A  A ✅ (frontend CI runs green against this branch's `openapi.json`)

**Evidence reviewed**
- **CI:** all five checks green (`build-test`, `docker-image`, `frontend`, `impeccable`, `conventional-title`).
- **Tests and coverage:** 177 backend tests; Domain 100% line and branch; overall 95.7%.
- **Property tests:** FsCheck covers the lockout ladder.
- **Docs:** no CON-/BLU-/GOV- edits.
- **Suppressions:** only the two EVO-005 sites (`CsrfProtection.cs`, `PwnedPasswordChecker.cs`), line-scoped with `REASON`/`REF`, plus generated migrations and the Sprint 1 test helper.

**Code reviewed by the Architect**
- **`LockoutPolicy` / `SignInService`:**
  - Matches CON-001 §2.4: 15/30/60/1440 min, 24 h escalation window, reset on full success.
  - Locked and wrong-password answers are identical, and the password is checked even while locked (equal cost).
  - Counters reset only after **all** factors pass, so knowing the password does not grant unlimited code guesses.
  - Work runs under a per-user row lock, so concurrent guesses cannot beat the counter.
  - Unknown/demo users still pay for a password hash.
  - Every path writes an audit row.
- **`CsrfProtection`:**
  - The antiforgery state cookie is `__Host-`, HttpOnly, Secure, Strict. `XSRF-TOKEN` is readable by script, as the contract requires.
  - Webhooks are the only exemption.
  - A stale-session 401 clears the cookie and issues a fresh token.
- **`PwnedPasswordChecker`:** 5-character prefix only, `Add-Padding`, generic User-Agent, fails open with a type-only warning log. SHA-1 is used solely as a lookup key.
- **`RegistrationService`:** same status, body and slow work on both branches; existing users get an "already registered" mail.
- **`PasswordResetService`:** token verified under the user lock, the reset clears the lockout and ends all sessions.
- **Reviewed from the first stub PR:** `AuthPolicies`, `SessionCookieSetup`.

**Findings (none blocking)**
- **Advisory → SPR-008-BE hardening:** `forgot-password` does a little more work for a real account (token plus queued mail) than for an unknown one. A timing difference could reveal whether an email has an account. Bounded by the 10/min/IP limiter. Evaluate a constant-work path.
- **Contract questions → EVO-006:**
  - Item 3, TOTP ±2 (Human decision pending).
  - Item 1, `resend-confirmation` on the `auth` limiter.
- **SPR-002-FE T-029 conflict:** the sprint text asks for a lockout retry window in the problem response, but CON-001 §2.4 forbids revealing it. The contract wins; the T-029 criterion is corrected on `main`.
- **Accepted as implemented:**
  - Extra status codes (422/409 on MFA edge cases).
  - Audit event shapes: sign-out-everywhere stored as `logout` + `{"scope":"all_sessions"}`, reset as `password_changed` + `{"via":"reset"}`.
  - No audit rows for registration or confirmation (not in BLU-002 §3.17 or CON-001 §2.6).
  - Mail lost if the process is killed before delivery (outbox is in-process; revisit with a durable queue if volume warrants).
- **Not verified here:** real ACS delivery and live HIBP calls (stubbed in tests); `build-test` on a frontend-only PR (shows after merge).

**SECURITY-CRITICAL files reviewed by Human:** pending (39 files, listed in the PR body; priority order in the Architect's message)
**Verdict:** PASS (merge after Human review)
**Deploy approved:** N/A (no deploy target until A-022)
