---
id: SPR-008-ARCH
title: "Launch — Security Review, Real Linking, Release v1.0.0"
type: how-to
status: PLANNING
owner: architect
agents: [architect]
tags: [project-management, sprint, architect, audit]
related: [BCK-002, SPR-008-BE, SPR-008-FE, GOV-007, GOV-008]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Architect sprint for Phase 8. 10 BCK-002 items (A-053…A-062) covering infrastructure, audits, integration tests, and CODEX upkeep while SPR-008-BE and SPR-008-FE run. Items needing the Human: A-053.

# Sprint SPR-008-ARCH: Launch — Security Review, Real Linking, Release v1.0.0

**Phase:** 8
**Target:** Runs alongside SPR-008-BE / SPR-008-FE
**Agent(s):** Architect (AGT-001); Human for 👤 items
**Dependencies:** SPR-007-ARCH CLOSED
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

### A-053: 👤 Plaid Trial / production: Human completes the application, then stores production keys in Key Vault; Architect verifies the `realLinking` path with one real institution (owner only)
- **Category:** ARCH-INFRA
- **Dependencies:** Plaid approval (PRJ-001 §9 #10)
- **Deliverable:** Owner's real accounts linked
- **Status:** [ ] Not Started

### A-054: If the Plaid Trial is declined: write the Plan B EVO (SimpleFIN + Schwab + CSV) and re-plan
- **Category:** ARCH-CODEX
- **Dependencies:** Plaid decision
- **Deliverable:** EVO-NNN
- **Status:** [ ] Not Started

### A-055: Full security review: OWASP ASVS L2 spot-check, dependency audit, headers scan, secrets scan, cross-user isolation evidence
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-008-BE REVIEW
- **Deliverable:** Security report (VER-002)
- **Status:** [ ] Not Started

### A-056: Backup restore drill (PITR to a scratch server, then delete it)
- **Category:** ARCH-INFRA
- **Dependencies:** A-034
- **Deliverable:** Evidence in RUN-002
- **Status:** [ ] Not Started

### A-057: Alerts: availability ping, job failure alert, cost alerts verified
- **Category:** ARCH-INFRA
- **Dependencies:** A-022
- **Deliverable:** Alert rules
- **Status:** [ ] Not Started

### A-058: SPR-008-BE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-008-BE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-059: SPR-008-FE audit + final BLU-006 §14 UX audit across the app
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-008-FE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-060: Full regression: all E2E suites, Lighthouse, visual baselines, on the deployed environment
- **Category:** ARCH-INTEG
- **Dependencies:** A-058, A-059
- **Deliverable:** Report
- **Status:** [ ] Not Started

### A-061: Release v1.0.0: deploy, tag (Human approves), release notes, portfolio README (architecture diagram, screenshots, demo link, Storybook link)
- **Category:** ARCH-DEPLOY
- **Dependencies:** A-060
- **Deliverable:** Tag `v1.0.0`
- **Status:** [ ] Not Started

### A-062: Archive closed sprints to `90_ARCHIVE/`; retrospective EVO for V2 planning
- **Category:** ARCH-CODEX
- **Dependencies:** A-061
- **Deliverable:** Clean CODEX
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Category | Status | Human needed |
|:-----|:---------|:-------|:-------------|
| A-053 | ARCH-INFRA | [ ] | 👤 |
| A-054 | ARCH-CODEX | [ ] | — |
| A-055 | ARCH-AUDIT | [ ] | — |
| A-056 | ARCH-INFRA | [ ] | — |
| A-057 | ARCH-INFRA | [ ] | — |
| A-058 | ARCH-AUDIT | [ ] | — |
| A-059 | ARCH-AUDIT | [ ] | — |
| A-060 | ARCH-INTEG | [ ] | — |
| A-061 | ARCH-DEPLOY | [ ] | — |
| A-062 | ARCH-CODEX | [ ] | — |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| — | None | — | — | — |

---

## Sprint Completion Criteria

- [ ] SPR-008-BE and SPR-008-FE audited with verdicts recorded in their Audit Notes
- [ ] Integration/E2E deliverables for this phase green
- [ ] BCK-002 statuses and MANIFEST.yaml updated
- [ ] Phase summary reported to the Human

---

## Audit Notes (Architect)

[Phase summary, decisions, and follow-ups.]
