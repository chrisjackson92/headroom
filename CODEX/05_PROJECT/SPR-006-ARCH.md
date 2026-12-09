---
id: SPR-006-ARCH
title: "Budget Engine — Independent Verification, Audits, E2E"
type: how-to
status: PLANNING
owner: architect
agents: [architect]
tags: [project-management, sprint, architect, audit]
related: [BCK-002, SPR-006-BE, SPR-006-FE, GOV-007, GOV-008]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Architect sprint for Phase 6. 4 BCK-002 items (A-043…A-046) covering infrastructure, audits, integration tests, and CODEX upkeep while SPR-006-BE and SPR-006-FE run.

# Sprint SPR-006-ARCH: Budget Engine — Independent Verification, Audits, E2E

**Phase:** 6
**Target:** Runs alongside SPR-006-BE / SPR-006-FE
**Agent(s):** Architect (AGT-001); Human for 👤 items
**Dependencies:** SPR-005-ARCH CLOSED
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

### A-043: Independent check of BLU-005 §6 worked example and §7 edge cases against the API (not just unit tests)
- **Category:** ARCH-INTEG
- **Dependencies:** SPR-006-BE REVIEW
- **Deliverable:** Report
- **Status:** [ ] Not Started

### A-044: SPR-006-BE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-006-BE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-045: SPR-006-FE audit (glossary terms, info tooltips, wizard back links)
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-006-FE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-046: E2E: wizard (each preset + custom) → budget month → edit line → STS updates; month close with frozen clock
- **Category:** ARCH-INTEG
- **Dependencies:** A-044, A-045
- **Deliverable:** `e2e/budget.spec.ts`
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Category | Status | Human needed |
|:-----|:---------|:-------|:-------------|
| A-043 | ARCH-INTEG | [ ] | — |
| A-044 | ARCH-AUDIT | [ ] | — |
| A-045 | ARCH-AUDIT | [ ] | — |
| A-046 | ARCH-INTEG | [ ] | — |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| — | None | — | — | — |

---

## Sprint Completion Criteria

- [ ] SPR-006-BE and SPR-006-FE audited with verdicts recorded in their Audit Notes
- [ ] Integration/E2E deliverables for this phase green
- [ ] BCK-002 statuses and MANIFEST.yaml updated
- [ ] Phase summary reported to the Human

---

## Audit Notes (Architect)

[Phase summary, decisions, and follow-ups.]
