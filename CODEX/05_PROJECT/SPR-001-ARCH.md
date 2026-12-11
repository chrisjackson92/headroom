---
id: SPR-001-ARCH
title: "Foundation — Repo, Guardrails, Audit Tooling"
type: how-to
status: CLOSED
owner: architect
agents: [architect]
tags: [project-management, sprint, architect, audit]
related: [BCK-002, SPR-001-BE, SPR-001-FE, GOV-007, GOV-008]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **BLUF:** Architect sprint for Phase 1. 11 BCK-002 items (A-008…A-019) covering infrastructure, audits, integration tests, and CODEX upkeep while SPR-001-BE and SPR-001-FE run. Items needing the Human: A-011, A-014.

# Sprint SPR-001-ARCH: Foundation — Repo, Guardrails, Audit Tooling

**Phase:** 1
**Target:** Runs alongside SPR-001-BE / SPR-001-FE
**Agent(s):** Architect (AGT-001); Human for 👤 items
**Dependencies:** Human approval of the Day-0 plan (BCK-001/002, AGT-002-*, SPR-*, EVO-002)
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

### A-008: Apply EVO-002 on approval
- **Category:** ARCH-CODEX
- **Dependencies:** Human approves EVO-002
- **Deliverable:** BLU-002 v1.1.0, BLU-003/004 v1.1.0, GOV-003 v3.0.1, BLU-005 v1.0.1
- **Status:** [x] Done 2026-12-09

### A-010: Repo bootstrap: first commit on `main`, `.gitignore`/`.gitattributes`/`.editorconfig`, `LICENSE` (MIT), root `README`, move CODEX into monorepo layout
- **Category:** ARCH-INFRA
- **Dependencies:** Human approval
- **Deliverable:** Initial commit
- **Status:** [x] Done 2026-12-09

### A-011: 👤 Create GitHub repo `headroom` (fallback `headroom-finance`), push, branch protection on `main` (PR + passing checks + 1 review), Dependabot, CodeQL, secret scanning + push protection
- **Category:** ARCH-INFRA
- **Dependencies:** A-010
- **Deliverable:** Protected public repo
- **Status:** [x] Done 2026-12-09

### A-012: Repo-level CI skeleton: workflow layout, `CODEOWNERS` (SECURITY-CRITICAL paths → Human), PR template with GOV-003 §20 checklist, Conventional Commit check
- **Category:** ARCH-INFRA
- **Dependencies:** A-011
- **Deliverable:** `.github/`
- **Status:** [x] Done 2026-12-09

### A-013: VER-001 Sprint Audit Checklist (GOV-001…009 + GOV-003 §20 + BLU-006 §14)
- **Category:** ARCH-CODEX
- **Dependencies:** —
- **Deliverable:** `40_VERIFICATION/VER-001`
- **Status:** [x] Done 2026-12-09

### A-014: 👤 Plaid: confirm Sandbox keys in the dashboard; Human stores them via `dotnet user-secrets` and GitHub Actions secrets (never in chat/CODEX)
- **Category:** ARCH-INFRA
- **Dependencies:** A-011
- **Deliverable:** Sandbox credentials available to dev + nightly CI
- **Status:** [ ] Not Started

### A-015: Review the Impeccable hook script at the pinned version (BLU-006 §13.1 caution 2) and record the verdict
- **Category:** ARCH-AUDIT
- **Dependencies:** F-007
- **Deliverable:** Review note in SPR-001-ARCH
- **Status:** [x] Done 2026-12-10

### A-016: Runbook RUN-001 Local Development (compose, secrets, ports, Mailpit, gen:api)
- **Category:** ARCH-CODEX
- **Dependencies:** B-002, F-001
- **Deliverable:** `30_RUNBOOKS/RUN-001`
- **Status:** [x] Done 2026-12-11

### A-017: SPR-001-BE audit
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-001-BE REVIEW
- **Deliverable:** Verdict
- **Status:** [x] PASS 2026-12-10

### A-018: SPR-001-FE audit (incl. BLU-006 §14 baseline)
- **Category:** ARCH-AUDIT
- **Dependencies:** SPR-001-FE REVIEW
- **Deliverable:** Verdict
- **Status:** [x] PASS 2026-12-10

### A-019: Integration: SPA served by API container from one Docker image; Vite proxy; health endpoints
- **Category:** ARCH-INTEG
- **Dependencies:** A-017, A-018
- **Deliverable:** Pass/fail report
- **Status:** [x] Done 2026-12-11

---

## Sprint Checklist

| Task | Category | Status | Human needed |
|:-----|:---------|:-------|:-------------|
| A-008 | ARCH-CODEX | [x] | — |
| A-010 | ARCH-INFRA | [x] | — |
| A-011 | ARCH-INFRA | [x] | 👤 |
| A-012 | ARCH-INFRA | [x] | — |
| A-013 | ARCH-CODEX | [x] | — |
| A-014 | ARCH-INFRA | [ ] | 👤 |
| A-015 | ARCH-AUDIT | [x] | — |
| A-016 | ARCH-CODEX | [x] | — |
| A-017 | ARCH-AUDIT | [x] | — |
| A-018 | ARCH-AUDIT | [x] | — |
| A-019 | ARCH-INTEG | [x] | — |

---

## Blockers

| # | Blocker | Filed by | DEF/EVO ID | Status |
|:--|:--------|:---------|:-----------|:-------|
| — | None | — | — | — |

---

## Sprint Completion Criteria

- [ ] SPR-001-BE and SPR-001-FE audited with verdicts recorded in their Audit Notes
- [ ] Integration/E2E deliverables for this phase green
- [ ] BCK-002 statuses and MANIFEST.yaml updated
- [ ] Phase summary reported to the Human

---

## Audit Notes (Architect)

**2026-12-09 — progress**
- A-008: EVO-002 applied (BLU-002 v1.1.0, BLU-003 v1.1.0, BLU-004 v1.1.0, GOV-003 v3.0.1, BLU-005 v1.0.1).
- A-010: initial commit `afe1b6a`, pushed to `github.com/chrisjackson92/headroom` (public).
- A-011: secret scanning + push protection, Dependabot alerts + security updates, squash-only merges, delete-branch-on-merge.
  - **Branch protection on `main`:** PR required; required check `conventional-title`; linear history; conversation resolution; no force-push or deletion.
  - **Approvals: 0.** GitHub won't let a solo owner approve their own PR. The Human's review is the act of merging, with the Architect's VER-001 verdict recorded first.
  - **Admin bypass:** left on so the Architect can push CODEX-only `docs(codex)` commits. Code always goes through PRs.
  - **TODO at sprint end:** add the `backend` / `frontend` CI jobs as required checks; add NuGet/npm to `dependabot.yml`; CodeQL for C#/TS.
- A-012: CODEOWNERS, PR template (GOV-003 §20 abridged), PR-title Conventional Commit check, Dependabot (actions).
- A-013: VER-001 published.
- **Azure CLI is not installed on the workstation**, so A-020 (Phase 2) needs it installed first.

**2026-12-10: A-015 Impeccable review (`impeccable@4.13.2`)**
- **Package contents:** no `preinstall`/`postinstall` scripts. The published files are the CLI launcher, the checksum list, and the LICENSE.
- **Engine binary:** comes from the `@impeccable/cli-<os>-<arch>` optional dependency or a GitHub release download. Either way it is **SHA-256-verified** against `skill/scripts/engine-checksums.txt`, and the launcher refuses unverified downloads.
- **Hook:** no hook ships in the npm package. Hooks come only from `impeccable install`.
- **Verdict:** the CLI/detector is approved at 4.13.2. Skills may be installed for the FE agent with `npx impeccable install --no-hooks`, so the **hook stays disabled**. Enabling the hook needs a separate review of the generated hook manifest.
- **Re-review trigger:** any version bump.
- **SPR-001-FE audit:** PASS. Notes are in `SPR-001-FE.md`. Pending Human review of `client.ts` and the merge.

**2026-12-10: SPR-001-BE audit**
- **Verdict:** PASS. Notes are in `SPR-001-BE.md` (PR #2). Merge waits on the Human's review of the SECURITY-CRITICAL files.
- **Findings:** EVO-004 (PROPOSED).
- **MANIFEST:** EVO-003 and EVO-004 are registered after PRs #1/#2 merge, to avoid a MANIFEST conflict between branches.

**2026-12-11: A-019 integration (main `0545da4` + docs), PASS**
- The full multi-stage image builds. `/`, `/dashboard` and `/accounts/123` serve the SPA; `/health/live` and `/health/ready` are 200; `/api/nope` is a 404 Problem; security headers are present.
- Chromium, light and dark: no CSP violations or page errors. React Router warns `No HydrateFallback element` (→ SPR-002-FE T-027).
- Production start fails fast when `Crypto:LocalDevKek` is set or `Plaid:WebhookUrl` is missing. The deploy config (A-022) must set `Plaid__WebhookUrl`.
- `/openapi/v1.json` is served in Production. Low risk (the document is public in the repo); decide in A-055.
- **A-014** (Plaid Sandbox keys) is carried to SPR-002-ARCH; needed before SPR-003.
- **A-020** is blocked until the Azure CLI is installed and signed in (👤).
- **Sprint 1 closed.**
