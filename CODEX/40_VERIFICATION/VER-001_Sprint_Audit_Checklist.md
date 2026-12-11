---
id: VER-001
title: "Sprint Audit Checklist — Headroom"
type: reference
status: APPROVED
owner: architect
agents: [architect, tester]
tags: [verification, audit, governance, quality]
related: [GOV-001, GOV-002, GOV-003, GOV-004, GOV-005, GOV-006, GOV-007, GOV-008, GOV-009, BLU-006, CON-001, CON-002]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.1
---

> **BLUF:** The Architect runs this checklist against every sprint PR before recommending a merge.
> - **PASS** requires every applicable gate below.
> - **FAIL** files a `DEF-` for each failed item and returns the sprint to `ACTIVE`.
> - **Recording:** the verdict goes in the sprint doc's *Audit Notes*. SECURITY-CRITICAL changes also need the Human's sign-off there.

# Sprint Audit Checklist — Headroom

---

## 1. How to Run an Audit

1. **Confirm readiness:** the sprint status is `REVIEW`, the PR is open, and CI is green.
2. **Read the diff against the sprint doc.** Every task's deliverables and acceptance criteria must have evidence: a test, a screenshot, or a command output.
3. **Work through §2–§6.** Mark each line ✅ / ❌ / N/A. A ❌ needs a `DEF-` link.
4. **Run the Architect-level checks** in §7 for this phase (contract compliance, E2E).
5. **Record the result** in *Audit Notes*: verdict, DEF list, and the Human sign-off line for SECURITY-CRITICAL changes.

**Contract-stub PRs** (EVO-002) are audited with §3 only: route, method, policy, DTO fields, and status codes vs. CON-002.

---

## 2. Process (GOV-005, GOV-007, GOV-009)

| # | Check |
|:--|:------|
| P-1 | One sprint branch `feature/SPR-NNN-XX-<slug>`; PR title is a Conventional Commit with the sprint scope |
| P-2 | Commits reference task IDs (`T-NNN`); no unrelated changes |
| P-3 | Sprint doc task statuses updated; Blockers table current; every open DEF/EVO linked |
| P-4 | No CON-/BLU-/GOV- doc edited by a developer agent |
| P-5 | PR template filled in completely (tasks, contracts, SECURITY-CRITICAL files, test evidence) |

## 3. Contracts (CON-001, CON-002, BLU-002)

| # | Check |
|:--|:------|
| C-1 | Every route in scope matches CON-002: path, method, auth policy, request/response DTO fields, nullability, status and error codes |
| C-2 | `backend/openapi.json` regenerated; `frontend/src/lib/api/schema.d.ts` regenerated; CI drift checks green |
| C-3 | Errors are RFC 9457 with CON-001 §3.2 codes; 422 carries field `errors` |
| C-4 | JSON conventions (CON-001 §8): camelCase, enum strings, money ≤ 2 dp, `Date`/`Month` strings, nulls present, keyset paging |
| C-5 | Schema changes match BLU-002 exactly (snapshot test); migrations have working `Down()`; no merged migration edited |
| C-6 | Frontend never computes financial totals; never hand-writes or casts around API types |

## 4. Code Quality & Security (GOV-003 v3.0.1)

| # | Check |
|:--|:------|
| Q-1 | Zero warnings; analyzers/ESLint clean; no new suppressions without `REASON:` + `REF:` |
| Q-2 | GOV-003 §20 checklist satisfied (function size, complexity, docs, guard clauses, constants) |
| Q-3 | Only allowlisted dependencies (BLU-003 §12, BLU-004 §11, BLU-006 §15), exact pins, lockfiles committed |
| Q-4 | **Security (§15):** no secrets in code or config; tokens/passwords/account numbers never logged or returned; parameterized queries; user scoping on every query; `IgnoreQueryFilters`/`[AllowAnonymous]` only in allowlisted places |
| Q-5 | **Money/time (§16):** `decimal`; explicit `MidpointRounding.AwayFromZero` at boundaries; `DateOnly`; `TimeProvider` only |
| Q-6 | **SECURITY-CRITICAL areas** (auth, lockout, policies/query filters, crypto, providers, webhooks, BLU-005 engines) are marked in code, listed in the PR, and **reviewed by the Human** |
| Q-7 | Backend layering holds: entities never above Application; controllers thin; Mapperly/hand mapping only |
| Q-8 | Frontend structure per BLU-004 §2; Recharts only inside `components/charts`; tokens only (no stray hex) |

## 5. Tests (GOV-002)

| # | Check |
|:--|:------|
| T-1 | Every new source file has its test counterpart per AGT-002-BE/FE §7 |
| T-2 | Coverage gates: Domain ≥ 95% line + branch; backend overall ≥ 80%; frontend `src/` ≥ 80% |
| T-3 | Each new route: happy path, 401/403, **cross-user 404**, 422 shape, CSRF on unsafe methods |
| T-4 | Domain engines: property tests for invariants; BLU-005 §6 worked example exact (from SPR-006) |
| T-5 | Jobs: idempotency test (run twice → same state) |
| T-6 | Frontend: four data states per page; forms test client validation and server 422 mapping; Playwright + axe for new flows; stories for new domain/chart components |
| T-7 | No skipped, focused (`.only`), or flaky-quarantined tests without a DEF |

## 6. Errors, Logging, Infrastructure (GOV-004, GOV-006, GOV-008)

| # | Check |
|:--|:------|
| E-1 | No try/catch in controllers; custom exceptions mapped centrally; provider failures map to contract codes |
| E-2 | Jobs isolate per-user failures and record `job_runs` |
| L-1 | Structured logging (templates, not interpolation); `TraceId` present; GUID-only user identity in app logs |
| L-2 | Frontend has no `console.*` in `src/` |
| I-1 | Secrets only via user-secrets / Key Vault / GitHub secrets; options validated on start |
| I-2 | No in-process schedulers; jobs are CLI commands |
| I-3 | Infra changes are Bicep only, with `what-if` output attached |

## 7. UX Audit (frontend sprints; BLU-006 §14)

| # | Check |
|:--|:------|
| U-1 | Nielsen heuristics 1–10 per BLU-006 §14: no "major issue" |
| U-2 | Impeccable `audit` + `critique` scores in PR; no critical findings; detector: no **new** error-level findings (from SPR-002-FE on) |
| U-3 | WCAG 2.2 AA: keyboard path, focus visible, targets ≥ 24 px, contrast, `aria-live` for async status; axe 0 serious/critical |
| U-4 | Charts: form per BLU-004 §7.3, palette slots fixed, legend rules, **View as table**, no dual axis, status colors only with icon + label |
| U-5 | Copy follows BLU-006 voice and glossary; money display per BLU-006 §4 |
| U-6 | Lighthouse budgets (BLU-006 §12) and visual baselines green once enabled (SPR-007-FE onward) |

## 8. Architect-Level Checks (GOV-007 §9.5)

| # | Check |
|:--|:------|
| A-0 | **Paired sprints are verified together:** before either PR gets a verdict, the frontend's typecheck, tests and drift check run against the backend branch's `openapi.json` |
| A-1 | Contract compliance: every FE hook calls a route that exists in `openapi.json` with matching params (A-R2) |
| A-2 | Phase E2E suite (BCK-002) green against Docker Compose |
| A-3 | After deploy (from Phase 3): smoke test, logs reviewed, no new alerts |

---

## Audit Notes Template (paste into the sprint doc)

```
**Audit date:** YYYY-MM-DD   **PR:** #NN   **Commit:** <sha>
**Sections:** P ✅  C ✅  Q ✅  T ✅  E/L/I ✅  U ✅/N/A  A ✅
**DEFs filed:** none | DEF-NNN, …
**SECURITY-CRITICAL files reviewed by Human:** <name/date> | N/A
**Verdict:** PASS / FAIL
**Deploy approved:** YES / NO
```

---

> *"An audit that can't fail isn't an audit."*
