<!-- GENERATED FROM CODEX — DO NOT EDIT. Run `npm run design:sync`. -->

# Headroom — Product and UX Context

> Sources: BLU-006 v1.0.0, BLU-004 v1.1.0. CODEX wins over this file and over Impeccable (BLU-006 §1).

## 1. Precedence

```
CON-001/CON-002  >  BLU-004 (architecture, chart palette & forms)  >  BLU-005 (budget semantics)
   >  BLU-006 (this doc)  >  GOV-003 §8 (React/TS coding rules)  >  Impeccable / external guidelines
```

If an Impeccable rule or external guideline conflicts with a CODEX document, the CODEX document wins. The conflicting detector rule is disabled in config with a `REASON:` (GOV-003 §18).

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

## 9. Motion & Feedback

- **Duration:** ≤ 200 ms for UI transitions; chart enter animations ≤ 400 ms.
- **Easing:** `ease-out` for enter, `ease-in` for exit.
- **Reduced motion:** `prefers-reduced-motion: reduce` disables all non-essential motion, including chart animation.
- **No motion on numbers:** money figures do not "count up" (it misrepresents values mid-animation and harms screen readers).
- **Toasts:** success toasts auto-dismiss after 5 s and are announced politely. Errors that need action are **not** toasts; they are inline or banners.

## 10. Data Tables (Carbon-derived)

- **Alignment:** numbers right-aligned with tabular figures; text left-aligned; dates left-aligned.
- **Header and density:** sticky header; row height 48 px (comfortable) with a 40 px "compact" toggle on Transactions.
- **Sorting:** sortable columns show `aria-sort` and an icon. The default sort is stated in the header.
- **Totals:** a totals row is visually separated and announced.
- **Mobile:** below `md`, tables collapse to a **card list** (merchant + amount on line 1; date + category on line 2). No horizontal scrolling for primary tables.
- **Long lists:** use keyset "Load more" (CON-001 §8), not page numbers. Virtualize above 500 rendered rows.

## 11. Accessibility Additions (beyond GOV-003 §8.3)

- **Focus:** a visible focus ring, 2 px `--primary` with a 2 px offset, never removed.
- **Keyboard shortcuts:** `/` focuses transaction search, `g d` goes to the dashboard. Documented under "?" and never required.
- **Charts:** follow BLU-004 §7.4 (table view, keyboard navigation, live region).
- **Landmarks and headings:** every page has one `<h1>`, a `<main>`, and a skip link; heading levels are sequential.
- **Language:** `lang="en"`.
