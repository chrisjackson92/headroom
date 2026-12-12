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
- **Status:** [ ] Not Started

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
| A-028 | ARCH-INTEG | [ ] | — |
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
