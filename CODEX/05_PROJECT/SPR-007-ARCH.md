---
id: SPR-007-ARCH
title: "Demo & Reports — Dataviz Audit, Performance, Storybook Pages"
type: how-to
status: PLANNING
owner: architect
agents: [architect]
tags: [project-management, sprint, architect, audit]
related: [BCK-002, SPR-007-BE, SPR-007-FE, GOV-007, GOV-008]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Architect sprint for Phase 7. 6 BCK-002 items (A-047…A-052) covering infrastructure, audits, integration tests, and CODEX upkeep while SPR-007-BE and SPR-007-FE run.

# Sprint SPR-007-ARCH: Demo & Reports — Dataviz Audit, Performance, Storybook Pages

**Phase:** 7
**Target:** Runs alongside SPR-007-BE / SPR-007-FE
**Agent(s):** Architect (AGT-001); Human for 👤 items
**Dependencies:** SPR-006-ARCH CLOSED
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

### A-047: Validate chart palette usage + chart-form table (BLU-004 §7.2/§7.3) on every report; dataviz anti-pattern check
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-007-FE REVIEW
- **Deliverable:** Report
- **Status:** [ ] Not Started

### A-048: Dashboard p95 < 300 ms on the B1ms-equivalent with demo data
- **Category:** ARCH-INTEG
- **Dependencies:** B-042
- **Deliverable:** Report
- **Status:** [ ] Not Started

### A-049: SPR-007-BE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-007-BE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-050: SPR-007-FE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-007-FE REVIEW
- **Deliverable:** Verdict
- **Status:** [ ] Not Started

### A-051: E2E: "Try the demo" → dashboard → reports tabs (+ table views) → demo-restricted action blocked
- **Category:** ARCH-INTEG
- **Dependencies:** A-049, A-050
- **Deliverable:** `e2e/demo.spec.ts`
- **Status:** [ ] Not Started

### A-052: Storybook → GitHub Pages workflow
- **Category:** ARCH-DEPLOY
- **Dependencies:** F-007
- **Deliverable:** Public Storybook URL
- **Status:** [ ] Not Started

---

## Sprint Checklist

| Task | Category | Status | Human needed |
|:-----|:---------|:-------|:-------------|
| A-047 | ARCH-AUDIT | [ ] | — |
| A-048 | ARCH-INTEG | [ ] | — |
| A-049 | ARCH-AUDIT | [ ] | — |
| A-050 | ARCH-AUDIT | [ ] | — |
| A-051 | ARCH-INTEG | [ ] | — |
| A-052 | ARCH-DEPLOY | [ ] | — |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| — | None | — | — | — |

---

## Sprint Completion Criteria

- [ ] SPR-007-BE and SPR-007-FE audited with verdicts recorded in their Audit Notes
- [ ] Integration/E2E deliverables for this phase green
- [ ] BCK-002 statuses and MANIFEST.yaml updated
- [ ] Phase summary reported to the Human

---

## Audit Notes (Architect)

[Phase summary, decisions, and follow-ups.]
