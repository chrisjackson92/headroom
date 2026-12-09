---
id: EVO-001
title: "GOV-003 Coding Standard — Modernization and Alignment with Headroom Blueprints"
type: proposal
status: APPROVED
owner: architect
agents: [architect]
tags: [governance, coding, standards, evolution]
related: [GOV-003, BLU-003, BLU-004, CON-001, GOV-002, GOV-004]
created: 2026-12-09
updated: 2026-12-09
version: 0.1.0
---

> **BLUF:** GOV-003 v2.2.0 (March 2026) **contradicts two approved blueprints** (repositories, AutoMapper), cites **superseded standards** (RFC 7807, WCAG 2.1, ESLint legacy config), and **lacks rules this project most needs**: security coding, money and time handling, supply chain, and agent guardrails.
>
> This proposal has 24 items in 4 groups:
> - **C** Contradictions (must fix)
> - **U** Outdated (should fix)
> - **A** Additions
> - **R** Removals and relaxations
>
> On approval, the changes are applied as **GOV-003 v3.0.0**, with one small amendment to BLU-003 (item U-7).

---

## Group C — Contradicts Approved Blueprints (must fix)

| # | GOV-003 today | Problem | Proposed |
|:--|:--------------|:--------|:---------|
| C-1 | §9.1: "DbContext is accessed ONLY through repositories" (+ checklist) | BLU-003 (approved) uses `IAppDbContext` in Application services with no generic repository | "Data access goes through `IAppDbContext` in Application services. Controllers and Domain never touch EF. Repositories are allowed only for complex reusable queries" |
| C-2 | §9.4 example uses `_mapper.Map<>` (AutoMapper) | BLU-003 mandates hand-written `ToDto()` mapping. AutoMapper also became commercially licensed in 2025 | Replace the examples with `entity.ToDto()`. Add a rule: "No reflection-based mappers" |
| C-3 | §8.5 example: `TREND_COLORS = { positive: emerald, negative: rose }` | BLU-004 §7.2 reserves green/red for status; income and expense are not green and red | Replace the example with a neutral one; add a cross-reference to BLU-004 §7.2 |

---

## Group U — Outdated (should fix)

| # | Today | Proposed | Why |
|:--|:------|:---------|:----|
| U-1 | "RFC 7807 Problem Details" | **RFC 9457** | 9457 obsoleted 7807 (2023); CON-001 already uses 9457 |
| U-2 | WCAG **2.1** AA | **WCAG 2.2 AA** | 2.2 (Oct 2023) adds criteria that matter here: **3.3.8 Accessible Authentication** (allow paste and password managers on login and MFA fields), **2.4.11 Focus Not Obscured** (sticky headers), **2.5.8 Target Size** (24×24 px minimum) |
| U-3 | §8.3 "`aria-label` on every container", `role="status"` on skeletons | "Semantic HTML and visible labels first. ARIA only when no native element or visible label fits. Loading regions use `aria-busy="true"` plus a single polite live region" | Blanket `aria-label`s override visible text and make screen-reader output worse ("no ARIA is better than bad ARIA") |
| U-4 | §12.3 ESLint profile in legacy `.eslintrc` `extends` form | Flat config `eslint.config.js`: `typescript-eslint` `strictTypeChecked` + `stylisticTypeChecked`, `react-hooks` (incl. React Compiler rules), `jsx-a11y` strict, `@tanstack/eslint-plugin-query`; drop `plugin:react/recommended` (obsolete with the JSX transform) | Flat config is the ESLint default; eslintrc is deprecated and removed in current majors |
| U-5 | §8.1 tsconfig | Add `noUncheckedIndexedAccess`, `exactOptionalPropertyTypes`, `noFallthroughCasesInSwitch`, `verbatimModuleSyntax`, `noImplicitOverride` | Matches BLU-004 §1.1; catches real bugs |
| U-6 | §9.6 `AnalysisLevel: latest-all` + §9.7 StyleCop.Analyzers | `AnalysisLevel: latest-recommended` + `EnforceCodeStyleInBuild` + a curated `.editorconfig` (security CA rules raised to error) + SonarAnalyzer.CSharp; **drop StyleCop** | `latest-all` + warnings-as-errors produces hundreds of low-value findings that agents silence with suppressions. StyleCop's last stable release is 2019-era; `.editorconfig` + IDE rules now cover naming and format |
| U-7 | (BLU-003) custom `IClock` | Use .NET's built-in **`TimeProvider`** (and `FakeTimeProvider` in tests) | In the BCL since .NET 8; supports timers; standard for reviewers. **Requires a one-line BLU-003 amendment** |
| U-8 | §9.3 "Private fields `_camelCase`" | Add: **primary constructors** are allowed for DI (`class GoalService(IAppDbContext db)`); `sealed` by default; `record` for DTOs; `required` members; file-scoped namespaces | Modern C# 12–14 idioms, already used in BLU-003 examples |
| U-9 | §11 "Safety-critical → independent reviewer" (DO-178C DAL-A) | Re-map to Headroom: **`SECURITY-CRITICAL`** = auth/lockout, authorization policies and query filters, crypto and credential handling, webhook verification, money engines (BLU-005). These require Architect audit **and** Human review before merge. Marker: `// SECURITY-CRITICAL: requires independent review` | Flight-software levels don't map to a web app; these areas do |

---

## Group A — Additions

### A-1 Security Coding Rules (new §, aligned to OWASP ASVS 5.0)

1. **SQL:** EF LINQ or `FromSqlInterpolated`/`ExecuteSql` (parameterized) only. **`FromSqlRaw` with concatenation is forbidden.**
2. **XSS:** **`dangerouslySetInnerHTML` is forbidden.** No `eval`, `new Function`, or `innerHTML`.
3. **Secrets:** none in code, config files, tests, or logs. Tokens, passwords, TOTP codes, emails, and amounts go through the redacting logger (GOV-006).
4. **Crypto:** BCL primitives only (`AesGcm`, `RandomNumberGenerator`, `CryptographicOperations.FixedTimeEquals` for token comparison). **No custom crypto. No `System.Random` for security.**
5. **Authorization:** `[AllowAnonymous]` and `IgnoreQueryFilters()` require a `// REF:` to the CON-/BLU- section that permits them (architecture test enforces).
6. **Redirects:** only to validated same-origin relative paths.
7. **Deserialization:** `System.Text.Json` only, no polymorphic type-name handling. Request size limits stay at the defaults or lower.

### A-2 Money, Dates and Time Rules (new §)

| Rule | C# | TypeScript |
|:-----|:---|:-----------|
| Money type | `decimal` only. `double`/`float` for money is **forbidden** (analyzer banned-API list) | `number` for display only; **no arithmetic on money** except chart scaling |
| Rounding | Round only at defined boundaries, to 2 dp, **always with an explicit `MidpointRounding.AwayFromZero`** (never the default ToEven) | — |
| Calendar dates | `DateOnly` ↔ Postgres `DATE` | `lib/dates.ts` helpers; **`new Date("YYYY-MM-DD")` is banned** (lint rule) |
| Instants | `DateTimeOffset` (UTC) ↔ `TIMESTAMPTZ` | ISO strings; `Intl.DateTimeFormat` with the user's time zone |
| "Now" | `TimeProvider` only. **`DateTime.Now`/`UtcNow` is banned** (banned-API analyzer) | — |
| Sign convention | Inflow +, outflow − (BLU-002 §1.1); provider adapters normalize | Same |

### A-3 Supply Chain (new §)

- **Lockfiles committed:** `packages.lock.json` (`RestorePackagesWithLockFile`) and `package-lock.json`. CI uses `--locked-mode` / `npm ci`.
- **Audits:** NuGet audit on (direct + transitive) and `npm audit --audit-level=high` in CI; high or critical findings fail the build.
- **Updates and secrets:** Dependabot for NuGet, npm, Actions, and Docker. GitHub secret scanning + push protection on.
- **GitHub Actions** pinned to full commit SHAs.
- **New dependencies** need an EVO entry, or must already be listed in BLU-003/BLU-004. Agents may not add packages on their own.

### A-4 Agent Guardrails (new §)

- **Lint and analyzer suppressions** (`eslint-disable`, `#pragma warning disable`, `[SuppressMessage]`) require `// REASON:` plus a `REF:` to a DEF or EVO.
- **Tests:** no skipped tests (`.skip`, `[Fact(Skip=)]`) and no weakened assertions to get green. File a DEF instead.
- **TODOs** must reference a backlog or defect ID: `// TODO(BCK-014): …`. Orphan TODOs fail lint.
- **Generated code** (`Migrations/`, `schema.d.ts`, `components/ui/` from shadcn) is exempt from size, comment, and assertion rules and is never hand-edited (except shadcn components, by design).
- **No speculative abstractions:** no interface with one implementation unless it crosses a layer boundary or is needed for a test fake (BLU-003 §1.1 list).

### A-5 EF Core and Logging Practices (extend §9)

- **EF:** reads use `AsNoTracking()` + projection; lazy loading is off; no queries in loops (N+1); bulk changes via `ExecuteUpdate/ExecuteDelete`; every migration is reviewed against BLU-002.
- **Logging:** message templates only (`logger.LogInformation("Synced {Count} transactions", n)`), **never string interpolation** (CA2254 as error). Use `[LoggerMessage]` source-generated logging in the sync pipeline and jobs.

### A-6 Commit and PR Conventions (new §)

- Conventional Commits (`feat(budget): …`, `fix(sync): …`).
- One sprint task per PR. The PR description references the `SPR-` task and the `CON-`/`BLU-` sections touched.
- CI must be green before merge.

---

## Group R — Removals and Relaxations

| # | Today | Proposed | Why |
|:--|:------|:---------|:----|
| R-1 | "Assertion density ≥2 per non-trivial function" (undefined for C#/TS) | **Define what counts:** C# guard clauses (`ArgumentNullException.ThrowIfNull`, `ArgumentOutOfRangeException.ThrowIfNegative`, domain invariant throws); TS `invariant()` or Zod parse at boundaries. **Target ≥ 1** for Domain engines and public Application methods; not required for controllers, DTOs, mapping | Undefined, it produces `Debug.Assert` noise (stripped in Release) |
| R-2 | "File header comment on every file" + "docstring on every public function" | **Required:** XML docs on public members in **Domain** and **Application abstractions**; file headers on non-trivial modules. **Not required:** DTO records, controllers (OpenAPI attributes document them), generated code | Mandatory boilerplate on 300 DTO files becomes noise that hides meaningful comments |
| R-3 | One limit of 60 lines for all functions incl. React components | Hooks and utilities ≤ 60; **React components ≤ 150** (already §8.2); C# methods ≤ 60 | Resolves an internal contradiction between §8.2 and §12 |
| R-4 | Python (§6), C/C++ (§7), Ruff/Clang-Tidy profiles (§13.1–13.2) | Keep the text, but add a banner: **"Not applicable to Headroom"** | Prevents agents from applying irrelevant rules; keeps the template reusable |
| R-5 | §8.4 "`data-testid` on every component root" | Keep, plus a **query priority**: tests use `getByRole`/`getByLabelText` first; `data-testid` for E2E stability and non-semantic regions | Role-based queries also verify accessibility |
| R-6 | Power of 10 rule 3, "No dynamic allocation in hot loops" | Mark N/A for C#/TS except the sync pipeline (batch sizes are bounded) | GC languages; not meaningful here |

---

## Impact

- **GOV-003:** v2.2.0 → **v3.0.0** (breaking: checklist items change).
- **BLU-003:** v1.0.0 → **v1.0.1** (U-7: `IClock` → `TimeProvider`; C-1 already consistent).
- **No schema or contract (CON-) changes.**
- **Agent boot docs** (AGT-002-BE/FE, next step) will cite GOV-003 v3.0.0 sections.

## Decision

**2026-12-09:** all items APPROVED by the Human and applied (GOV-003 v3.0.0, BLU-003 v1.0.1), C-2 was delegated by the Human to the Architect, who chose **option A**: Mapperly for 1:1 mappings, hand-written for computed DTOs, reflection mappers forbidden (GOV-003 §9.3.2, BLU-003 v1.0.2).
