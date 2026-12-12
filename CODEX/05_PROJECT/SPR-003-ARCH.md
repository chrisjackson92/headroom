---
id: SPR-003-ARCH
title: "Connections — Plaid Integration Checks, First Deploy (v0.1.0)"
type: how-to
status: ACTIVE
owner: architect
agents: [architect]
tags: [project-management, sprint, architect, audit]
related: [BCK-002, SPR-003-BE, SPR-003-FE, GOV-007, GOV-008]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Architect sprint for Phase 3. 8 BCK-002 items (A-028…A-035) covering infrastructure, audits, integration tests, and CODEX upkeep while SPR-003-BE and SPR-003-FE run.

# Sprint SPR-003-ARCH: Connections — Plaid Integration Checks, First Deploy (v0.1.0)

**Phase:** 3
**Target:** Runs alongside SPR-003-BE / SPR-003-FE
**Agent(s):** Architect (AGT-001); Human for 👤 items
**Dependencies:** SPR-002-ARCH CLOSED
**Contracts:** All (audit scope)

---

## ⚠️ Mandatory Compliance — Every Task

> All tasks in this sprint MUST incorporate these governance standards. They are not optional and not deferred.

| Governance Doc | Sprint Requirement |
|:---------------|:-------------------|
| **GOV-001** | Every new CODEX doc has frontmatter + BLUF and is registered in MANIFEST.yaml the same session |
| **GOV-002** | Architect-level tests per GOV-007 §9.5: contract compliance, E2E, performance |
| **GOV-003** | Audits apply GOV-003 §20 + VER-001; SECURITY-CRITICAL reviews co-signed by the Human |
| **GOV-004** | Audit failures become `DEF-` docs with severity per GOV-004 |
| **GOV-005** | Architect merges only after audit PASS + Human approval; tags only with Human approval |
| **GOV-006** | Production logs/alerts reviewed after each deploy |
| **GOV-007** | BCK-002 and sprint statuses kept current; MANIFEST never stale |
| **GOV-008** | Infra as code (Bicep) only; OIDC to Azure, no long-lived cloud secrets; cost alerts active |
| **GOV-009** | Safe command execution for all infra/CLI work |

**Acceptance gate:** No task is considered complete unless ALL applicable governance requirements are met.

---

## Architect Tasks

### A-028: Verify the Plaid Link CSP (`frame-src`, `script-src`, `connect-src`) against current Plaid docs in a real browser
- **Category:** ARCH-INTEG
- **Dependencies:** F-018
- **Deliverable:** CSP confirmed or EVO raised
- **Status:** [x] Done 2026-12-12 (CSP verified; connect-src narrowed, EVO for CON-001 section 5 needed)

### A-029: Configure the Plaid webhook URL per environment; verify webhook JWT end to end against the deployed app (sandbox `fire_webhook`)
- **Category:** ARCH-INTEG
- **Dependencies:** A-022, B-022
- **Deliverable:** Evidence
- **Status:** [ ] Not Started

### A-030: SECURITY-CRITICAL review: envelope encryption, Key Vault wrap, token never logged/returned, account deletion
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-003-BE REVIEW
- **Deliverable:** Signed review
- **Status:** [x] Done 2026-12-12 (PASS; Human review of security-critical files done)

### A-031: SPR-003-BE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-003-BE REVIEW
- **Deliverable:** Verdict
- **Status:** [x] Done 2026-12-12 (PASS; Human review of security-critical files done)

### A-032: SPR-003-FE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-003-FE REVIEW
- **Deliverable:** Verdict
- **Status:** [x] Done 2026-12-12 (PASS; Human review of security-critical files done)

### A-033: E2E: Plaid Sandbox link → sync → accounts + net worth → disconnect (keep history) → delete account
- **Category:** ARCH-INTEG
- **Dependencies:** A-031, A-032
- **Deliverable:** `e2e/connections.spec.ts`
- **Status:** [x] Done 2026-12-12 (passes locally against real Plaid Sandbox; skips without keys; not run in CI)

### A-034: Deploy v0.1.0 to Azure; smoke test; tag `v0.1.0` (Human approves the tag)
- **Category:** ARCH-DEPLOY
- **Dependencies:** A-033
- **Deliverable:** Live URL + tag
- **Status:** [ ] Not Started

### A-035: RUN-002 Deploy & Rollback runbook; RUN-003 Incident / key rotation runbook
- **Category:** ARCH-CODEX
- **Dependencies:** A-034
- **Deliverable:** `30_RUNBOOKS/`
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Category | Status | Human needed |
|:-----|:---------|:-------|:-------------|
| A-028 | ARCH-INTEG | [x] | 2026-12-12 |
| A-029 | ARCH-INTEG | [ ] | — |
| A-030 | ARCH-AUDIT | [x] | PASS 2026-12-12 |
| A-031 | ARCH-AUDIT | [x] | PASS 2026-12-12 |
| A-032 | ARCH-AUDIT | [x] | PASS 2026-12-12 |
| A-033 | ARCH-INTEG | [x] | 2026-12-12 |
| A-034 | ARCH-DEPLOY | [ ] | — |
| A-035 | ARCH-CODEX | [ ] | — |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| — | None | — | — | — |

---

## Sprint Completion Criteria

- [ ] SPR-003-BE and SPR-003-FE audited with verdicts recorded in their Audit Notes
- [ ] Integration/E2E deliverables for this phase green
- [ ] BCK-002 statuses and MANIFEST.yaml updated
- [ ] Phase summary reported to the Human

---

## Audit Notes (Architect)

[Phase summary, decisions, and follow-ups.]

### A-028: Plaid Link CSP verification (2026-12-12)

Run: real Chromium (Playwright 1.65), API on :5080 serving the built SPA from wwwroot (so the CSP header applies to the page), Postgres + Mailpit from docker-compose.e2e.yml, real Plaid Sandbox keys. Flow: register, confirm, sign in, Settings > Connections, "Link a sandbox account", Plaid Link (continue without phone, First Platypus Bank, user_good / pass_good, Share data). The link completed and the first sync finished ("Last synced"), under the enforced CSP.

Plaid docs (plaid.com/docs/link/web, fetched 2026-12-12): `frame-src https://cdn.plaid.com/`, `script-src` for `https://cdn.plaid.com/link/v2/stable/link-initialize.js`, `connect-src https://production.plaid.com/` (sandbox: `https://sandbox.plaid.com`). No `img-src` guidance. No wildcard is documented.

Requests by origin and initiator:
- Parent document (our page): `https://cdn.plaid.com` script (link-initialize.js) and the iframe document. Nothing else.
- Inside the cross-origin Link iframe (governed by Plaid's own CSP, not ours): cdn.plaid.com scripts/fonts/styles/images, `https://sandbox.plaid.com` fetch/xhr, `https://analytics.plaid.com` fetch.

CSP violations in the enforced run: zero from Plaid. Three `script-src` violations of `eval` from `/assets/schemas-*.js` (zod's JIT probes `new Function`, on /register, /confirm-email, /login). Not Plaid; zod catches it and falls back, so nothing breaks, but it is console noise on every page that loads the schema chunk. Follow-up (frontend): configure zod `jitless: true`, or accept.

Change: `connect-src` narrowed from `https://*.plaid.com` to `https://production.plaid.com https://sandbox.plaid.com` (the hosts Plaid documents for the two environments the app supports). The wildcard was broader than documented and the parent page makes no Plaid connect requests. Re-ran the full link flow against the narrowed policy: same result, no new violations. Test `SecurityHeaderTests` updated and green.

EVO needed: CON-001 section 5 (Security headers table) still shows `connect-src 'self' https://*.plaid.com`. It must change to `connect-src 'self' https://production.plaid.com https://sandbox.plaid.com` (CON-001 v1.0.3). Not edited here (CON/BLU/GOV are Architect-owned). Caveats: OAuth institutions redirect the whole page to the bank and back (no CSP impact on our page); production Link was not exercised (no production keys), the production host rests on Plaid's docs.

Evidence (not committed): screenshots and the violation/origin log under the local temp dir csp-probe.
