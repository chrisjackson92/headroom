---
id: SPR-002-ARCH
title: "Identity & Security — Azure Infrastructure, Auth Review"
type: how-to
status: PLANNING
owner: architect
agents: [architect]
tags: [project-management, sprint, architect, audit]
related: [BCK-002, SPR-002-BE, SPR-002-FE, GOV-007, GOV-008]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Architect sprint for Phase 2. 8 BCK-002 items (A-020…A-027) covering infrastructure, audits, integration tests, and CODEX upkeep while SPR-002-BE and SPR-002-FE run. Items needing the Human: A-020.

# Sprint SPR-002-ARCH: Identity & Security — Azure Infrastructure, Auth Review

**Phase:** 2
**Target:** Runs alongside SPR-002-BE / SPR-002-FE
**Agent(s):** Architect (AGT-001); Human for 👤 items
**Dependencies:** SPR-001-ARCH CLOSED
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

### A-020: 👤 Azure: free account / subscription, resource group, Cost Management budget alerts $15/$20
- **Category:** ARCH-INFRA
- **Dependencies:** Human signs up
- **Deliverable:** Subscription ready
- **Status:** [ ] Not Started

### A-021: Bicep (`infra/azure`): Log Analytics (0.15 GB cap), Container Apps env, Key Vault (RBAC) + KEK `hr-kek`, PostgreSQL B1ms (firewall, TLS, 7-day backups), ACS Email, user-assigned managed identity
- **Category:** ARCH-INFRA
- **Dependencies:** A-020
- **Deliverable:** `infra/azure/*.bicep` + `what-if` output
- **Status:** [ ] Not Started

### A-022: Deploy workflow: GitHub OIDC → Azure (no stored cloud secrets), build image → ghcr.io, run EF migration bundle, deploy API + Jobs (cron per GOV-008 §8)
- **Category:** ARCH-DEPLOY
- **Dependencies:** A-021
- **Deliverable:** `.github/workflows/deploy.yml`
- **Status:** [ ] Not Started

### A-023: Verify `Security__TrustedProxyNetworks` against the actual Container Apps ingress (BLU-003 §10 "confirm")
- **Category:** ARCH-INFRA
- **Dependencies:** A-022
- **Deliverable:** Config value + evidence
- **Status:** [ ] Not Started

### A-024: SECURITY-CRITICAL review of auth (cookie, antiforgery, lockout, MFA, audit, rate limits) with the Human
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-002-BE REVIEW
- **Deliverable:** Signed review in SPR-002-ARCH
- **Status:** [ ] Not Started

### A-025: SPR-002-BE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-002-BE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-026: SPR-002-FE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-002-FE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-027: E2E: register → confirm (Mailpit) → login → MFA enroll → logout → MFA login; lockout progression; reset clears lock
- **Category:** ARCH-INTEG
- **Dependencies:** A-025, A-026
- **Deliverable:** Playwright suite `e2e/auth.spec.ts`
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Category | Status | Human needed |
|:-----|:---------|:-------|:-------------|
| A-020 | ARCH-INFRA | [ ] | 👤 |
| A-021 | ARCH-INFRA | [ ] | — |
| A-022 | ARCH-DEPLOY | [ ] | — |
| A-023 | ARCH-INFRA | [ ] | — |
| A-024 | ARCH-AUDIT | [ ] | — |
| A-025 | ARCH-AUDIT | [ ] | — |
| A-026 | ARCH-AUDIT | [ ] | — |
| A-027 | ARCH-INTEG | [ ] | — |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| — | None | — | — | — |

---

## Sprint Completion Criteria

- [ ] SPR-002-BE and SPR-002-FE audited with verdicts recorded in their Audit Notes
- [ ] Integration/E2E deliverables for this phase green
- [ ] BCK-002 statuses and MANIFEST.yaml updated
- [ ] Phase summary reported to the Human

---

## Audit Notes (Architect)

[Phase summary, decisions, and follow-ups.]
