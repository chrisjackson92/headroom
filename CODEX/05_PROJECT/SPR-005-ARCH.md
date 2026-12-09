---
id: SPR-005-ARCH
title: "Recurring & Goals — Audits, E2E"
type: how-to
status: PLANNING
owner: architect
agents: [architect]
tags: [project-management, sprint, architect, audit]
related: [BCK-002, SPR-005-BE, SPR-005-FE, GOV-007, GOV-008]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Architect sprint for Phase 5. 3 BCK-002 items (A-040…A-042) covering infrastructure, audits, integration tests, and CODEX upkeep while SPR-005-BE and SPR-005-FE run.

# Sprint SPR-005-ARCH: Recurring & Goals — Audits, E2E

**Phase:** 5
**Target:** Runs alongside SPR-005-BE / SPR-005-FE
**Agent(s):** Architect (AGT-001); Human for 👤 items
**Dependencies:** SPR-004-ARCH CLOSED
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

### A-040: SPR-005-BE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-005-BE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-041: SPR-005-FE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-005-FE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-042: E2E: confirm suggested recurring → upcoming; goal + contribution; sinking fund; spending limit progress
- **Category:** ARCH-INTEG
- **Dependencies:** A-040, A-041
- **Deliverable:** `e2e/planning.spec.ts`
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Category | Status | Human needed |
|:-----|:---------|:-------|:-------------|
| A-040 | ARCH-AUDIT | [ ] | — |
| A-041 | ARCH-AUDIT | [ ] | — |
| A-042 | ARCH-INTEG | [ ] | — |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| — | None | — | — | — |

---

## Sprint Completion Criteria

- [ ] SPR-005-BE and SPR-005-FE audited with verdicts recorded in their Audit Notes
- [ ] Integration/E2E deliverables for this phase green
- [ ] BCK-002 statuses and MANIFEST.yaml updated
- [ ] Phase summary reported to the Human

---

## Audit Notes (Architect)

[Phase summary, decisions, and follow-ups.]
