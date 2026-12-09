---
id: BLU-006
title: "UI/UX Standards Blueprint — Headroom"
type: reference
status: APPROVED
owner: architect
agents: [developer, tester, architect]
tags: [architecture, frontend, ux, accessibility, design-system, content]
related: [BLU-004, BLU-005, CON-001, CON-002, GOV-003, PRJ-001]
created: 2026-12-09
updated: 2026-12-09
version: 1.0.0
---

> **APPROVED by the Human on 2026-12-09.** The scope (Impeccable + Storybook + Playwright screenshots + Lighthouse CI + selected external guidelines) and the Impeccable caution list were approved in advance. Content choices are reported to the Human for review.

> **BLUF:** This defines **how Headroom looks, reads, and behaves**: layout, numbers, states, forms, wording, navigation, tables, motion, and performance budgets. It is backed by four automated gates:
> - **Impeccable** detector + agent commands (design quality)
> - **Storybook** + its a11y add-on (living style guide)
> - **Playwright screenshot tests** (visual regression)
> - **Lighthouse CI** (Core Web Vitals)
>
> External guidelines are adopted **selectively** (§2). Where anything conflicts, CODEX wins.

# UI/UX Standards Blueprint

> **"Calm numbers, clear next steps."**

---

## 1. Precedence

```
CON-001/CON-002  >  BLU-004 (architecture, chart palette & forms)  >  BLU-005 (budget semantics)
   >  BLU-006 (this doc)  >  GOV-003 §8 (React/TS coding rules)  >  Impeccable / external guidelines
```

If an Impeccable rule or external guideline conflicts with a CODEX document, the CODEX document wins. The conflicting detector rule is disabled in config with a `REASON:` (GOV-003 §18).

---

## 2. External Sources Adopted (and Not Adopted)

| Source | Adopted for | Section |
|:-------|:------------|:--------|
| **GOV.UK Design System** | Form layout, validation timing, error summary + inline errors, error message wording, "one thing per page" for the wizard, back links | §7 |
| **Nielsen's 10 Usability Heuristics** | Architect audit checklist for every frontend sprint | §14 |
| **Laws of UX** | Hick's (≤ 5 primary nav items on mobile), Fitts's (target sizes, primary action placement), Jakob's (conventional patterns), Doherty threshold (feedback < 400 ms), Peak-End (wizard ends on a clear win) | §6, §8, §9 |
| **Material Design 3 / Apple HIG** | Touch targets (44–48 px on touch), mobile bottom navigation, safe areas | §3, §8 |
| **IBM Carbon** | Data table rules (alignment, density, sticky headers, totals, mobile collapse) | §10 |
| **Shopify Polaris** | Content guidelines: empty states, actionable labels, plain language | §5, §6 |
| **Impeccable** | Agent design commands + deterministic slop detector in CI | §13.1 |
| **Storybook** | Living style guide, component states, a11y checks per story | §13.2 |
| **Playwright screenshots** | Visual regression on key pages | §13.3 |
| **Lighthouse CI** | Core Web Vitals and a11y score budgets | §12, §13.4 |

**Not adopted:**

| Tool | Why not |
|:-----|:--------|
| Figma / Penpot | Solo project; Storybook is the design source |
| Chromatic | Paid beyond the free tier; Playwright covers visual regression |
| Style Dictionary / W3C token pipeline | Single platform; the CSS variables in BLU-004 §7 are enough. Revisit if a native mobile app is built (V3) |
| Impeccable image generation | Requires OpenAI billing; not needed |

---

## 3. Layout, Spacing & Breakpoints

| Token | Value | Use |
|:------|:------|:----|
| Base unit | 4 px | All spacing is a multiple |
| Spacing scale | 4 · 8 · 12 · 16 · 24 · 32 · 48 · 64 | Tailwind `1 2 3 4 6 8 12 16` |
| Card padding | 24 px desktop / 16 px mobile | |
| Section gap | 32 px desktop / 24 px mobile | |
| Radius | 8 px cards, 6 px inputs and buttons, 4 px chart data ends | |
| Content max width | 1280 px (dashboard and reports); 720 px (forms, wizard, settings) | Readable line length |
| Breakpoints | `sm` 640 · `md` 768 · `lg` 1024 · `xl` 1280 | Mobile-first |
| Touch targets | ≥ 44×44 px on touch layouts (HIG / M3); ≥ 24×24 px everywhere (WCAG 2.5.8) | |

**Layout rules:**
- Single column below `md`; the dashboard uses a 12-column grid at `lg`+.
- **No nested cards** (also an Impeccable rule).
- **One primary action per view**, placed where the eye ends (bottom-right of forms on desktop; full-width bottom on mobile).
- Respect `env(safe-area-inset-*)` for the mobile bottom tab bar. `scroll-padding-top` equals the sticky header height (WCAG 2.4.11).

---

## 4. Numbers & Money Display

| Rule | Example |
|:-----|:--------|
| Full currency with cents in tables, forms, and details | `$1,234.56` |
| Abbreviate only in chart axes, sparklines, and stat-tile subtext | `$1.2k`, `$31k` |
| Outflows show a minus sign; inflows show a plus sign **in transaction lists only**; balances are unsigned with context | `−$42.10` · `+$2,310.00` · `Balance $3,481.22` |
| Direction is never shown by color alone (BLU-004 §7.2): use sign, arrow, or word | `↑ $120 vs last month` |
| Percent: whole numbers, except 1 decimal below 10% | `62%` · `4.5%` |
| Tabular figures in any vertically aligned column | `font-variant-numeric: tabular-nums` |
| Dates: `Dec 9` (current year), `Dec 9, 2025` (other years), `Today`/`Yesterday` in lists | |
| Months: `December 2026` in headings, `Dec` on axes | |
| Never display unrounded floats; all values come pre-rounded from the API | |

---

## 5. Content & Voice

**Voice:** calm, plain, specific, and **non-judgmental about money**. Second person, sentence case, no exclamation marks on money states, no guilt, no jargon.

| Situation | ✅ Write | ❌ Don't |
|:----------|:---------|:--------|
| Over budget | "You're $40 over in Dining this month." | "You overspent!" / "Uh oh!" |
| Negative STS | "Bills and savings are $85 more than expected income this month. [See what's planned]" | "You're broke this month." |
| On track | "On track: $59/day left for flexible spending." | "Great job!!! 🎉" |
| Empty transactions | "No transactions yet. Link an account to import them automatically." [Link account] | "Nothing here." |
| Sync error | "We couldn't reach Chase. Your data is from Dec 8. [Reconnect]" | "Error 502" |
| Button labels | Verb + object: "Save budget", "Link account", "Create rule" | "Submit", "OK", "Click here" |

**Glossary (consistent terms):**
- Safe-to-Spend
- Flexible spending
- Bills (UI word for `fixed`)
- Sinking fund (UI: "Savings for upcoming expenses" with an info tooltip)
- Goal
- Spending limit
- Rollover
- Budget style
- Connection (UI: "Linked account")

Error messages follow GOV.UK: say what's wrong and how to fix it, e.g., "Enter an amount greater than $0".

---

## 6. States (every data view implements all that apply)

| State | Spec |
|:------|:-----|
| **Loading** | Skeleton matching the final layout. Show after 300 ms (no flash for fast responses). `aria-busy="true"` on the region. No full-page spinners after first load |
| **Empty** | Explain why, plus one primary action (Polaris). The first-run dashboard routes to the wizard or "Link an account" |
| **Error** | What happened + what to do + "Try again". 5xx shows the `traceId` in small text (BLU-004 §8) |
| **Stale** | If `lastSyncedAt` is more than 24 h old, or a connection needs reauth: a non-blocking banner with "Reconnect" / "Refresh" |
| **Partial** | Pending transactions are styled muted with a "Pending" label. Numbers that include pending items say so in a tooltip |
| **Demo** | A persistent `DemoBanner`: "You're exploring a demo with sample data. [Create your own account]" |
| **Feedback** | Every action acknowledges within 400 ms (Doherty): button loading state → toast on success. Destructive actions confirm in a dialog that names the object ("Delete rule 'Starbucks → Coffee'?") |

---

## 7. Forms & Validation (GOV.UK patterns)

1. **Labels** above fields, always visible. Placeholders are never labels. Hint text sits under the label.
2. **Validation timing:** on submit first. After a failed submit, re-validate a field on blur. Never validate while the user is typing the first time.
3. **Errors:** an **error summary** at the top (`role="alert"`, focus moves to it) with links to each field, **plus** an inline message above the field. The page `<title>` is prefixed with "Error: ".
4. Server `422` errors map to the same pattern (BLU-004 §5.2).
5. **Mark optional fields** "(optional)"; don't asterisk required fields.
6. **Inputs:**
   - Money uses `inputmode="decimal"` with a leading `$` adornment and accepts `1,234.56`.
   - Dates use a native date input on mobile and the shadcn date picker on desktop.
   - Correct `autocomplete` everywhere: `email`, `current-password`, `new-password`, `one-time-code` (WCAG 3.3.8).
7. **Wizard** (BLU-005 §5): one topic per step, a step indicator ("Step 2 of 6"), back link, progress kept across steps (WCAG 3.3.7). It ends on a **summary with the user's first Safe-to-Spend figure** (Peak-End).
8. **Password fields** have a show/hide toggle and allow paste.

---

## 8. Navigation & Information Architecture

| Surface | Items |
|:--------|:------|
| Desktop sidebar | Dashboard · Transactions · Budget · Goals · Reports · Accounts · Recurring — then Settings (bottom) |
| Mobile bottom bar (≤ 5, Hick's law) | Dashboard · Transactions · Budget · Reports · More (Accounts, Goals, Recurring, Settings) |
| Top bar | Page title, last-synced indicator with "Refresh", user menu |

**Rules:**
- Breadcrumbs only on detail pages (`Accounts › Chase Checking`).
- The browser back button always works; filters live in the URL (BLU-004 §1.1).
- Conventional patterns over novel ones (Jakob's law).

---

## 9. Motion & Feedback

- **Duration:** ≤ 200 ms for UI transitions; chart enter animations ≤ 400 ms.
- **Easing:** `ease-out` for enter, `ease-in` for exit.
- **Reduced motion:** `prefers-reduced-motion: reduce` disables all non-essential motion, including chart animation.
- **No motion on numbers:** money figures do not "count up" (it misrepresents values mid-animation and harms screen readers).
- **Toasts:** success toasts auto-dismiss after 5 s and are announced politely. Errors that need action are **not** toasts; they are inline or banners.

---

## 10. Data Tables (Carbon-derived)

- **Alignment:** numbers right-aligned with tabular figures; text left-aligned; dates left-aligned.
- **Header and density:** sticky header; row height 48 px (comfortable) with a 40 px "compact" toggle on Transactions.
- **Sorting:** sortable columns show `aria-sort` and an icon. The default sort is stated in the header.
- **Totals:** a totals row is visually separated and announced.
- **Mobile:** below `md`, tables collapse to a **card list** (merchant + amount on line 1; date + category on line 2). No horizontal scrolling for primary tables.
- **Long lists:** use keyset "Load more" (CON-001 §8), not page numbers. Virtualize above 500 rendered rows.

---

## 11. Accessibility Additions (beyond GOV-003 §8.3)

- **Focus:** a visible focus ring, 2 px `--primary` with a 2 px offset, never removed.
- **Keyboard shortcuts:** `/` focuses transaction search, `g d` goes to the dashboard. Documented under "?" and never required.
- **Charts:** follow BLU-004 §7.4 (table view, keyboard navigation, live region).
- **Landmarks and headings:** every page has one `<h1>`, a `<main>`, and a skip link; heading levels are sequential.
- **Language:** `lang="en"`.

---

## 12. Performance Budgets (Lighthouse CI, measured on a warm container)

| Metric | Budget (mobile profile) | Budget (desktop) |
|:-------|:------------------------|:-----------------|
| LCP | ≤ 2.5 s | ≤ 1.5 s |
| INP (lab proxy: TBT) | TBT ≤ 200 ms | TBT ≤ 100 ms |
| CLS | ≤ 0.1 | ≤ 0.1 |
| Lighthouse Performance | ≥ 85 | ≥ 95 |
| Lighthouse Accessibility | **100** | **100** |
| Lighthouse Best Practices | ≥ 95 | ≥ 95 |
| Initial JS | ≤ 250 kB gzip (BLU-004 §9) | |

Cold-start latency (GOV-008 §10, 2–5 s) is excluded from these budgets by a warm-up request before measurement. It is a known, documented trade-off.

---

## 13. Tooling

### 13.1 Impeccable (approved with cautions)

| Rule | Detail |
|:-----|:-------|
| **Install** | Project scope in `frontend/` as a **pinned** dev dependency (exact version in `package.json` + lockfile). Updates go through Dependabot PRs and are reviewed (GOV-003 §17) |
| **Telemetry OFF** (caution 1) | `npx impeccable telemetry off` at setup, **and** `DO_NOT_TRACK=1` in CI and in agent environments |
| **Hook** (caution 2) | The design hook is enabled **only** in the Frontend Developer Agent's environment, **after the Architect reviews the hook script** at the pinned version. Hooks run even when commands are denied, so any version bump requires re-review before re-enabling |
| **Live mode BANNED** (caution 3) | `impeccable live` and any `impeccable:*` package scripts are forbidden. The CI lint step fails if such a script appears in `package.json` |
| **CODEX precedence** (caution 4) | Detector rules that conflict with CODEX are disabled in the Impeccable config, with `REASON:` + `REF:`. Initial review list: font rules (we use the system stack by design, BLU-004 §7.5); color and gradient rules vs. the validated chart palette (BLU-004 §7.2); any rule contradicting status-color semantics |
| **Single source of truth** (caution 5) | `PRODUCT.md` and `DESIGN.md` are **generated from BLU-006 + BLU-004 §7** by `npm run design:sync` and start with "GENERATED FROM CODEX — DO NOT EDIT". `/impeccable init` and `document` are **not** run interactively |
| **No image generation** | Not configured; no OpenAI key is provided |
| **Agent usage** | For every UI task, the Frontend Developer Agent runs `/impeccable audit` and `/impeccable critique` on the changed screens before opening the PR and pastes the scores and findings into the PR description. `polish`, `harden`, `clarify`, `adapt`, and `typeset` may be used; **steering commands that change visual direction** (`bolder`, `colorize`, `overdrive`, `delight`, `animate`) require an EVO because they could drift from BLU-004/BLU-006 |
| **CI** | The detector runs on `frontend/src` with **SARIF** output uploaded to GitHub code scanning (PR annotations). Sprint 1: report-only. From the first frontend sprint audit onward: **new** findings at error severity block the merge |

### 13.2 Storybook (living style guide)

- **Setup:** Storybook (React + Vite builder) with `@storybook/addon-a11y` and the Vitest add-on for interaction tests.
- **Required stories:** every component in `components/domain/` and `components/charts/` has stories for **default, loading, empty, error, long or edge content, dark mode, and the mobile viewport** (where applicable).
- **a11y:** add-on violations fail the Storybook test run in CI.
- **Docs:** stories double as the component documentation. GOV-003 §8.6 `@example` blocks link to the story.
- **Hosting:** the Storybook build is published to **GitHub Pages** on merge to `main` (free; a public design-system showcase for the portfolio).

### 13.3 Playwright Screenshot Tests

- **Pages:** Dashboard, Budget month, Transactions, Reports (each tab), Wizard step 5, Settings › Security.
- **Matrix:** light and dark × 390 px and 1280 px viewports.
- **Determinism:** runs against the **deterministic demo seed** (BLU-002-SD §4) with a frozen clock (`page.clock`), animations disabled, and fonts loaded.
- **Thresholds:** `maxDiffPixelRatio: 0.01`.
- **Baselines:** committed. Updating them requires a PR note explaining the intended visual change.

### 13.4 Lighthouse CI

- **When:** `@lhci/cli` runs on every PR that touches `frontend/`, against the Docker Compose build, logged in as the demo user.
- **Pages:** `/dashboard`, `/budget`, `/transactions`, `/reports?tab=trends`.
- **Gates:** §12 budgets are assertions (error level).

---

## 14. Architect UX Audit Checklist (Nielsen heuristics, Headroom-specific)

Run during every frontend sprint audit, together with the Impeccable `critique` score.

| # | Heuristic | Headroom check |
|:--|:----------|:---------------|
| 1 | Visibility of system status | Last-synced time visible; pending items marked; every action acknowledged < 400 ms |
| 2 | Match with the real world | Glossary terms (§5); months and dates in local format; signs per §4 |
| 3 | User control & freedom | Back links in the wizard; undo for recategorize (toast "Undo"); disconnect defaults to keep history |
| 4 | Consistency & standards | Tokens only; the same component for the same job; one primary action per view |
| 5 | Error prevention | Confirm destructive actions; duplicate-link guard message; month-closed explanation |
| 6 | Recognition over recall | Category picker shows the recent categories used for this merchant; filters visible as chips |
| 7 | Flexibility & efficiency | Bulk categorize; "create rule from this"; keyboard shortcuts |
| 8 | Aesthetic & minimalist design | No nested cards; ≤ 1 hero figure per page; Impeccable detector clean |
| 9 | Help users recover from errors | GOV.UK error summary; actionable sync errors with "Reconnect" |
| 10 | Help & documentation | Info tooltips on STS, rollover, sinking funds, budget styles; `/privacy`; shortcut help "?" |

**Pass criteria:**
- No heuristic is rated "major issue".
- Impeccable `critique` shows no critical findings.
- Lighthouse, Storybook a11y, and Playwright visuals are green.

---

## 15. Dependencies Approved by This Document (GOV-003 §17)

| Package | Scope | Purpose |
|:--------|:------|:--------|
| `impeccable` (pinned) | frontend devDependency | Agent design commands + detector |
| `storybook`, `@storybook/react-vite`, `@storybook/addon-a11y`, `@storybook/addon-vitest` | frontend devDependencies | Living style guide |
| `@lhci/cli` | frontend devDependency | Lighthouse CI |

Playwright and axe were already approved in BLU-004.
