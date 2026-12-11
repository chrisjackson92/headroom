---
id: BCK-002
title: "Architect Agent Backlog — Headroom"
type: planning
status: APPROVED
owner: architect
agents: [architect]
tags: [project-management, backlog, architect, audit, deployment]
related: [BCK-001, GOV-007, GOV-008, BLU-006, EVO-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.1.0
---

> **BLUF:** This is the Architect's work stream, which runs in parallel with developer sprints.
> - **Infrastructure:** Azure via Bicep, GitHub, CI/CD.
> - **Verification tooling:** VER-001 audit checklist, contract and E2E tests.
> - **Per-sprint audits and integration tests.**
> - **Deployments:** v0.1.0 after Phase 3, v1.0.0 after Phase 8.
> - **CODEX upkeep.**
>
> Items marked **👤** need the Human: account sign-ups, billing, credentials, or approvals. The Architect never handles the Human's personal credentials; it prepares the steps and the Human performs them.

# Architect Agent Backlog — Headroom

---

## Work Categories

| Category | Code | Description |
|:---------|:-----|:------------|
| **Infrastructure** | ARCH-INFRA | Environment setup, database provisioning, server configuration |
| **Audit** | ARCH-AUDIT | Sprint audit against contracts + GOV docs |
| **Integration** | ARCH-INTEG | Cross-service contract compliance testing |
| **Deploy** | ARCH-DEPLOY | Production deployment execution |
| **CODEX** | ARCH-CODEX | Document maintenance, MANIFEST, sprint creation |
| **Monitor** | ARCH-MON | Agent progress monitoring, blocker resolution |

---

## Backlog

### Planning (Day 0)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-001 | Infrastructure governance conversation | ARCH-INFRA | PRJ-001 | GOV-008 APPROVED v1.2.0 | [x] Done |
| A-002 | Blueprints & contracts | ARCH-CODEX | GOV-008 | BLU-002/-SD/003/004/005/006, CON-001/002 | [x] Done |
| A-003 | GOV-003 modernization | ARCH-CODEX | A-002 | EVO-001 → GOV-003 v3.0.0 | [x] Done |
| A-004 | Developer + architect backlogs | ARCH-CODEX | A-002 | BCK-001, BCK-002 | [x] Done (approved 2026-12-09) |
| A-005 | Agent boot documents | ARCH-CODEX | A-004 | AGT-002-BE, AGT-002-FE | [x] Done (approved 2026-12-09) |
| A-006 | All sprint documents (PLANNING) | ARCH-CODEX | A-004 | SPR-001…008 BE/FE/ARCH | [x] Done (approved 2026-12-09) |
| A-007 | Sprint-planning gaps proposal | ARCH-CODEX | A-006 | EVO-002 (PROPOSED) | [x] Done (approved 2026-12-09) |
| A-008 | Apply EVO-002 on approval | ARCH-CODEX | Human approves EVO-002 | BLU-002 v1.1.0, BLU-003/004 v1.1.0, GOV-003 v3.0.1, BLU-005 v1.0.1 | [x] Done |
| A-009 | MANIFEST sync | ARCH-CODEX | A-004…A-008 | All docs registered | [ ] Open (recurring) |

### Phase 1 — Foundation (SPR-001-ARCH)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-010 | Repo bootstrap: first commit on `main`, `.gitignore`/`.gitattributes`/`.editorconfig`, `LICENSE` (MIT), root `README`, move CODEX into monorepo layout | ARCH-INFRA | Human approval | Initial commit | [x] Done 2026-12-09 |
| A-011 | 👤 Create GitHub repo `headroom` (fallback `headroom-finance`), push, branch protection on `main` (PR + passing checks + 1 review), Dependabot, CodeQL, secret scanning + push protection | ARCH-INFRA | A-010 | Protected public repo | [x] Done 2026-12-09 |
| A-012 | Repo-level CI skeleton: workflow layout, `CODEOWNERS` (SECURITY-CRITICAL paths → Human), PR template with GOV-003 §20 checklist, Conventional Commit check | ARCH-INFRA | A-011 | `.github/` | [x] Done 2026-12-09 |
| A-013 | VER-001 Sprint Audit Checklist (GOV-001…009 + GOV-003 §20 + BLU-006 §14) | ARCH-CODEX | — | `40_VERIFICATION/VER-001` | [x] Done 2026-12-09 |
| A-014 | 👤 Plaid: confirm Sandbox keys in the dashboard; Human stores them via `dotnet user-secrets` and GitHub Actions secrets (never in chat/CODEX) | ARCH-INFRA | A-011 | Sandbox credentials available to dev + nightly CI | [ ] Open |
| A-015 | Review the Impeccable hook script at the pinned version (BLU-006 §13.1 caution 2) and record the verdict | ARCH-AUDIT | F-007 | Review note in SPR-001-ARCH | [x] Done 2026-12-10 |
| A-016 | Runbook RUN-001 Local Development (compose, secrets, ports, Mailpit, gen:api) | ARCH-CODEX | B-002, F-001 | `30_RUNBOOKS/RUN-001` | [x] Done 2026-12-11 |
| A-017 | SPR-001-BE audit | ARCH-AUDIT | SPR-001-BE REVIEW | Verdict | [x] PASS 2026-12-10 |
| A-018 | SPR-001-FE audit (incl. BLU-006 §14 baseline) | ARCH-AUDIT | SPR-001-FE REVIEW | Verdict | [x] PASS 2026-12-10 |
| A-019 | Integration: SPA served by API container from one Docker image; Vite proxy; health endpoints | ARCH-INTEG | A-017, A-018 | Pass/fail report | [x] PASS 2026-12-11 |

### Phase 2 — Identity & Security (SPR-002-ARCH)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-020 | 👤 Azure: free account / subscription, resource group, Cost Management budget alerts $15/$20 | ARCH-INFRA | Human signs up | Subscription ready | [ ] Open |
| A-021 | Bicep (`infra/azure`): Log Analytics (0.15 GB cap), Container Apps env, Key Vault (RBAC) + KEK `hr-kek`, PostgreSQL B1ms (firewall, TLS, 7-day backups), ACS Email, user-assigned managed identity | ARCH-INFRA | A-020 | `infra/azure/*.bicep` + `what-if` output | [ ] Open |
| A-022 | Deploy workflow: GitHub OIDC → Azure (no stored cloud secrets), build image → ghcr.io, run EF migration bundle, deploy API + Jobs (cron per GOV-008 §8) | ARCH-DEPLOY | A-021 | `.github/workflows/deploy.yml` | [ ] Open |
| A-023 | Verify `Security__TrustedProxyNetworks` against the actual Container Apps ingress (BLU-003 §10 "confirm") | ARCH-INFRA | A-022 | Config value + evidence | [ ] Open |
| A-024 | SECURITY-CRITICAL review of auth (cookie, antiforgery, lockout, MFA, audit, rate limits) with the Human | ARCH-AUDIT | SPR-002-BE REVIEW | Signed review in SPR-002-ARCH | [~] Architect part done; Human pending |
| A-025 | SPR-002-BE audit | ARCH-AUDIT | SPR-002-BE REVIEW | Verdict | [x] Done |
| A-026 | SPR-002-FE audit | ARCH-AUDIT | SPR-002-FE REVIEW | Verdict | [x] Done |
| A-027 | E2E: register → confirm (Mailpit) → login → MFA enroll → logout → MFA login; lockout progression; reset clears lock | ARCH-INTEG | A-025, A-026 | Playwright suite `e2e/auth.spec.ts` | [ ] Open |

### Phase 3 — Connections, Accounts & Net Worth (SPR-003-ARCH)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-028 | Verify the Plaid Link CSP (`frame-src`, `script-src`, `connect-src`) against current Plaid docs in a real browser | ARCH-INTEG | F-018 | CSP confirmed or EVO raised | [ ] Open |
| A-029 | Configure the Plaid webhook URL per environment; verify webhook JWT end to end against the deployed app (sandbox `fire_webhook`) | ARCH-INTEG | A-022, B-022 | Evidence | [ ] Open |
| A-030 | SECURITY-CRITICAL review: envelope encryption, Key Vault wrap, token never logged/returned, account deletion | ARCH-AUDIT | SPR-003-BE REVIEW | Signed review | [ ] Open |
| A-031 | SPR-003-BE audit | ARCH-AUDIT | SPR-003-BE REVIEW | Verdict | [ ] Open |
| A-032 | SPR-003-FE audit | ARCH-AUDIT | SPR-003-FE REVIEW | Verdict | [ ] Open |
| A-033 | E2E: Plaid Sandbox link → sync → accounts + net worth → disconnect (keep history) → delete account | ARCH-INTEG | A-031, A-032 | `e2e/connections.spec.ts` | [ ] Open |
| A-034 | Deploy v0.1.0 to Azure; smoke test; tag `v0.1.0` (Human approves the tag) | ARCH-DEPLOY | A-033 | Live URL + tag | [ ] Open |
| A-035 | RUN-002 Deploy & Rollback runbook; RUN-003 Incident / key rotation runbook | ARCH-CODEX | A-034 | `30_RUNBOOKS/` | [ ] Open |

### Phase 4 — Transactions & Categorization (SPR-004-ARCH)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-036 | SPR-004-BE audit (precedence invariant: user category never overwritten) | ARCH-AUDIT | SPR-004-BE REVIEW | Verdict | [ ] Open |
| A-037 | SPR-004-FE audit | ARCH-AUDIT | SPR-004-FE REVIEW | Verdict | [ ] Open |
| A-038 | E2E: recategorize + undo, create rule from transaction, apply to history, bulk categorize, export CSV | ARCH-INTEG | A-036, A-037 | `e2e/transactions.spec.ts` | [ ] Open |
| A-039 | Performance probe: transactions list p95 with 10k rows (k6 or bombardier, local) | ARCH-INTEG | A-036 | Report | [ ] Open |

### Phase 5 — Recurring, Goals & Limits (SPR-005-ARCH)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-040 | SPR-005-BE audit | ARCH-AUDIT | SPR-005-BE REVIEW | Verdict | [ ] Open |
| A-041 | SPR-005-FE audit | ARCH-AUDIT | SPR-005-FE REVIEW | Verdict | [ ] Open |
| A-042 | E2E: confirm suggested recurring → upcoming; goal + contribution; sinking fund; spending limit progress | ARCH-INTEG | A-040, A-041 | `e2e/planning.spec.ts` | [ ] Open |

### Phase 6 — Budget Engine (SPR-006-ARCH)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-043 | Independent check of BLU-005 §6 worked example and §7 edge cases against the API (not just unit tests) | ARCH-INTEG | SPR-006-BE REVIEW | Report | [ ] Open |
| A-044 | SPR-006-BE audit | ARCH-AUDIT | SPR-006-BE REVIEW | Verdict | [ ] Open |
| A-045 | SPR-006-FE audit (glossary terms, info tooltips, wizard back links) | ARCH-AUDIT | SPR-006-FE REVIEW | Verdict | [ ] Open |
| A-046 | E2E: wizard (each preset + custom) → budget month → edit line → STS updates; month close with frozen clock | ARCH-INTEG | A-044, A-045 | `e2e/budget.spec.ts` | [ ] Open |

### Phase 7 — Demo, Reports & Dashboard (SPR-007-ARCH)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-047 | Validate chart palette usage + chart-form table (BLU-004 §7.2/§7.3) on every report; dataviz anti-pattern check | ARCH-AUDIT | SPR-007-FE REVIEW | Report | [ ] Open |
| A-048 | Dashboard p95 < 300 ms on the B1ms-equivalent with demo data | ARCH-INTEG | B-042 | Report | [ ] Open |
| A-049 | SPR-007-BE audit | ARCH-AUDIT | SPR-007-BE REVIEW | Verdict | [ ] Open |
| A-050 | SPR-007-FE audit | ARCH-AUDIT | SPR-007-FE REVIEW | Verdict | [ ] Open |
| A-051 | E2E: "Try the demo" → dashboard → reports tabs (+ table views) → demo-restricted action blocked | ARCH-INTEG | A-049, A-050 | `e2e/demo.spec.ts` | [ ] Open |
| A-052 | Storybook → GitHub Pages workflow | ARCH-DEPLOY | F-007 | Public Storybook URL | [ ] Open |

### Phase 8 — Admin, Hardening & Launch (SPR-008-ARCH)

| ID | Task | Category | Dependencies | Deliverable | Status |
|:---|:-----|:---------|:-------------|:------------|:-------|
| A-053 | 👤 Plaid Trial / production: Human completes the application, then stores production keys in Key Vault; Architect verifies the `realLinking` path with one real institution (owner only) | ARCH-INFRA | Plaid approval (PRJ-001 §9 #10) | Owner's real accounts linked | [ ] Open |
| A-054 | If the Plaid Trial is declined: write the Plan B EVO (SimpleFIN + Schwab + CSV) and re-plan | ARCH-CODEX | Plaid decision | EVO-NNN | [ ] Open (conditional) |
| A-055 | Full security review: OWASP ASVS L2 spot-check, dependency audit, headers scan, secrets scan, cross-user isolation evidence | ARCH-AUDIT | SPR-008-BE REVIEW | Security report (VER-002) | [ ] Open |
| A-056 | Backup restore drill (PITR to a scratch server, then delete it) | ARCH-INFRA | A-034 | Evidence in RUN-002 | [ ] Open |
| A-057 | Alerts: availability ping, job failure alert, cost alerts verified | ARCH-INFRA | A-022 | Alert rules | [ ] Open |
| A-058 | SPR-008-BE audit | ARCH-AUDIT | SPR-008-BE REVIEW | Verdict | [ ] Open |
| A-059 | SPR-008-FE audit + final BLU-006 §14 UX audit across the app | ARCH-AUDIT | SPR-008-FE REVIEW | Verdict | [ ] Open |
| A-060 | Full regression: all E2E suites, Lighthouse, visual baselines, on the deployed environment | ARCH-INTEG | A-058, A-059 | Report | [ ] Open |
| A-061 | Release v1.0.0: deploy, tag (Human approves), release notes, portfolio README (architecture diagram, screenshots, demo link, Storybook link) | ARCH-DEPLOY | A-060 | Tag `v1.0.0` | [ ] Open |
| A-062 | Archive closed sprints to `90_ARCHIVE/`; retrospective EVO for V2 planning | ARCH-CODEX | A-061 | Clean CODEX | [ ] Open |

### Recurring (every phase)

| ID | Task | Category | Cadence |
|:---|:-----|:---------|:--------|
| A-R1 | Monitor sprint docs, unblock DEF/EVO items within one working session | ARCH-MON | Continuous |
| A-R2 | Cross-service contract compliance: FE hooks ↔ CON-002 ↔ `openapi.json` | ARCH-INTEG | Every phase |
| A-R3 | MANIFEST + sprint status upkeep | ARCH-CODEX | Every doc change |
| A-R4 | Dependabot / CodeQL triage | ARCH-AUDIT | Weekly |

---

> *"The Architect is never idle. When developers build, the Architect audits, tests, and prepares."*
