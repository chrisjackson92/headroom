---
id: SPR-002-FE
title: "Identity & Security — Auth Screens, MFA, Settings"
type: how-to
status: REVIEW
owner: architect
agents: [coder, tester]
tags: [project-management, sprint, workflow, frontend]
related: [BCK-001, AGT-002-FE, BLU-004, BLU-006, CON-001, CON-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Sprint SPR-002-FE delivers the session model and guards, registration and confirmation, login with MFA, password reset, profile and security settings (MFA enrollment, recovery codes, sessions, security history), idle-timeout UX, and the public landing and privacy pages. 8 tasks (T-027…T-034) for the Frontend Developer (AGT-002-FE). Scope-bounded. **Governance compliance is mandatory from task one.**

# Sprint SPR-002-FE: Identity & Security — Auth Screens, MFA, Settings

**Phase:** 2 — Identity & Security
**Target:** Scope-bounded (AI-agent pace)
**Agent(s):** Frontend Developer (AGT-002-FE)
**Dependencies:** SPR-001-FE CLOSED; SPR-002-BE contract-stub PR (T-018) merged
**Contracts:** CON-001 §2, §3 · CON-002 §1, §2
**Sprint branch:** `feature/SPR-002-FE-identity`

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | TSDoc on exported components/hooks/utilities with `@example` → story |
| **GOV-002** | AGT-002-FE §7 test matrix; stories for every domain/chart component; Playwright + axe for each new flow |
| **GOV-003** | v3.0.0 §8 (React/TS, WCAG 2.2 AA) + §13 (ESLint) + §15–§19; PR completes §20; BLU-006 §14 self-check. **Sprint focus:** **SECURITY-CRITICAL**: auth provider, returnTo handling, and MFA screens reviewed by Architect (A-024). No tokens or PII in storage |
| **GOV-004** | Route error boundaries; all API errors via `problem.ts`; GOV.UK error summary + inline errors on forms. **Sprint focus:** All forms use the GOV.UK pattern: error summary + inline field errors mapped from server 422 |
| **GOV-005** | Branch `feature/SPR-002-FE-identity`. Commits `feat(SPR-002-FE): T-XXX …`. One PR per sprint (EVO-002 item 3) |
| **GOV-006** | No `console.*` in `src/` |
| **GOV-007** | Tick tasks here as they finish; blockers → `DEF-` + Blockers table; missing API fields → `EVO-`, never cast around types |
| **GOV-008** | Same origin via Vite proxy; no CORS; `DO_NOT_TRACK=1`; Impeccable rules per BLU-006 §13.1 |
| **GOV-009** | Safe command execution: timeouts, no interactive prompts |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Frontend Developer Tasks

### T-027: Auth session and guards
- **Backlog:** F-010
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-018 merged
- **Contracts:** CON-001 §2.1–§2.3
- **Blueprints:** BLU-004 §4.1, §4.2
- **Deliverable:**
  - `AuthProvider` (parallel `csrf` + `me` bootstrap) with a router `HydrateFallback`, real `RequireAuth` / `RequireAdmin`, `hr:unauthenticated` → clear cache → `/login?returnTo=`
- **Acceptance criteria:**
  - `returnTo` accepts only same-origin relative paths (open-redirect test)
  - Cache cleared on sign-out (no previous user data visible)
  - Bootstrap `GET /api/auth/me` → 401 on a public route means "anonymous": no `hr:unauthenticated` redirect. The event redirects only from `RequireAuth` routes (SPR-001-FE audit advisory)
- **Status:** [x] Done

### T-028: Register and confirm email
- **Backlog:** F-011
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-027
- **Contracts:** CON-002 §1
- **Blueprints:** BLU-006 forms, voice
- **Deliverable:**
  - Register (password hint, breached-password error), check-your-email page, confirm-email landing, resend confirmation
- **Acceptance criteria:**
  - Server 422 → error summary focused + inline errors
  - Copy never reveals whether an email is registered
- **Status:** [x] Done

### T-029: Login and MFA step
- **Backlog:** F-012
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-027
- **Contracts:** CON-001 §2.3, §2.4, §6
- **Blueprints:** BLU-004 §4
- **Deliverable:**
  - Login; MFA step (code or recovery code toggle); lockout (`429` / locked) and `email_unconfirmed` messages with next steps
- **Acceptance criteria:**
  - Lockout message shows the retry window from the Problem response, not a hard-coded value
  - `autocomplete` attributes correct (`username`, `current-password`, `one-time-code`)
- **Status:** [x] Done

### T-030: Forgot and reset password
- **Backlog:** F-013
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-027
- **Contracts:** CON-002 §1
- **Blueprints:** BLU-006 forms
- **Deliverable:**
  - Forgot (always the same confirmation) and reset (token from link; `invalid_token` → request a new link)
- **Acceptance criteria:**
  - Reset success routes to login with a status message announced to screen readers
- **Status:** [x] Done

### T-031: Settings › Profile
- **Backlog:** F-014
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-027
- **Contracts:** CON-002 §2
- **Blueprints:** BLU-004 §6.1
- **Deliverable:**
  - Display name and time zone (searchable IANA list via `Intl.supportedValuesOf`)
- **Acceptance criteria:**
  - Saved state acknowledged < 400 ms (optimistic toast)
- **Status:** [x] Done

### T-032: Settings › Security
- **Backlog:** F-015
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-027
- **Contracts:** CON-002 §2
- **Blueprints:** BLU-006 tables; EVO-002 item 2
- **Deliverable:**
  - Change password; MFA enroll (QR via `qrcode.react` + manual key), enable, disable, regenerate recovery codes (shown once, copy/download)
  - Revoke all sessions; security events table (keyset 'load more')
- **Acceptance criteria:**
  - Recovery codes never persisted client-side beyond the dialog
  - Demo user sees these actions disabled with explanation (`notDemo`)
- **Status:** [x] Done

### T-033: Idle-timeout UX
- **Backlog:** F-016
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-027
- **Contracts:** CON-001 §2.1
- **Blueprints:** WCAG 2.2.1
- **Deliverable:**
  - Client idle timer warns before the 30-min server idle timeout with a 'Stay signed in' action; session-expired screen
- **Acceptance criteria:**
  - Warning dialog is keyboard- and screen-reader-accessible; extending works (WCAG 2.2.1 Timing Adjustable)
- **Status:** [x] Done

### T-034: Landing and privacy pages
- **Backlog:** F-017
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-013 (SPR-001)
- **Contracts:** —
- **Blueprints:** BLU-004 §6.1; BLU-006 voice
- **Deliverable:**
  - Landing (value proposition, screenshots placeholder, 'Try the demo' button stub until SPR-007); `/privacy` incl. IP logging, data retention, deletion, Plaid disclosure
- **Acceptance criteria:**
  - Lighthouse a11y = 100 on both pages
- **Status:** [x] Done

### T-099: Destructive tokens and enter/exit animations
- **Backlog:** EVO follow-up
- **Branch:** `feature/SPR-002-FE-identity`
- **Dependencies:** T-018 merged
- **Contracts:** —
- **Blueprints:** BLU-004 §7.1; BLU-006 §9; EVO-003
- **Deliverable:**
  - `--destructive` `#c62828` / `#f97066` and `--destructive-foreground` in `globals.css`; re-enable the destructive button and `FormMessage` variants
  - Own enter/exit keyframes (≤ 200 ms) for dialog, dropdown and tooltip; disabled under `prefers-reduced-motion`
- **Acceptance criteria:**
  - Contrast test covers both new tokens at ≥ 4.5:1
  - No `tw-animate-css` dependency
- **Status:** [x] Done

---

## Sprint Checklist

| Task | Agent | Status | Branch | Audited |
|:-----|:------|:-------|:-------|:--------|
| T-027 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |
| T-028 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |
| T-029 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |
| T-030 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |
| T-031 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |
| T-032 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |
| T-033 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |
| T-034 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |
| T-099 | FE | [x] | `feature/SPR-002-FE-identity` | [ ] |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| 1 | EVO-002 approval (idempotency table, allowlist, PR rule, carry recalculation) | Architect | EVO-002 | Resolved 2026-12-09 |
| 2 | T-029 criterion "lockout message shows the retry window from the Problem response" conflicts with CON-001 §2.4: a locked account answers `401 invalid_credentials` with no window. Implemented per contract: generic hint after 3 consecutive failures (in-memory count); `429` uses the `Retry-After` header | FE | n/a (CON-001 §2.4) | Resolved by Architect |
| 3 | T-034 privacy policy states no retention periods or deletion SLA: none are fixed in any CON-/BLU-/BCK- doc. Wording is general; owner to supply figures before launch | FE | n/a | Open (owner decision) |
| 4 | T-034 "Lighthouse a11y = 100" could not be run: `@lhci/cli` is not installed and adding it is outside BLU-004 §11. axe (WCAG 2.2 AA, light and dark, 390 and 1280 px) reports zero violations on both pages | FE | n/a | Open (unverified) |

---

## Sprint Completion Criteria

- [ ] All tasks pass acceptance criteria
- [ ] All GOV compliance checks pass (Architect audit)
- [ ] All checks pass: `npm run typecheck && npm run lint && npm run test && npm run test:e2e && npm run test-storybook`
- [ ] CI green on the sprint PR
- [ ] Impeccable `audit` + `critique` scores pasted in the PR; BLU-006 §14 self-check done
- [ ] Architect audit complete (VER-001 checklist)
- [ ] No open `DEF-` reports against this sprint

---

## Audit Notes (Architect)

**Audit date:** 2026-12-12   **PR:** #5
**Sections:** P ✅  C ✅  Q ✅  T ✅  U ✅ (axe zero violations, light/dark, 390/1280)  A ✅  Lighthouse/Impeccable scores: unverified (see below)

**Evidence reviewed**
- **CI:** `frontend`, `impeccable` and `conventional-title` are green.
- **A-0 pair check:** `schema.d.ts` regenerated from the backend branch's real `openapi.json` (PR #4). The only differences are path ordering (269/269 lines), and `tsc --noEmit` passes. The FE therefore works against the real backend contract.
- **Governance:** no CON/BLU/GOV edits. The only package added is `qrcode.react` 4.2.0, which I accept as an addition to the BLU-004 §11 allowlist (QR display for MFA enrollment).
- **T-029:** matches CON-001 §2.4: no retry window from the Problem, in-memory failure count, `Retry-After` header for 429 only.
- **Storage:** `localStorage` is used only for the theme. Nothing sensitive, and recovery codes are never persisted.

**Findings (none blocking)**
- **Open owner decision:** the privacy page has no retention or deletion figures. Owner to supply them before launch (tracked for SPR-008).
- **Unverified:** Lighthouse a11y = 100 (axe used as proxy) and Impeccable audit/critique scores (detector only, per policy).
- **To re-check after PR #4 merges:** `git merge origin/main` and `npm run check:api-drift`.

**SECURITY-CRITICAL files reviewed by Human:** pending (14 files, listed in the PR)
**Verdict:** PASS (merge after PR #4 and Human review)
**Deploy approved:** N/A
