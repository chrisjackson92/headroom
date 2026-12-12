<!-- GENERATED FROM CODEX — DO NOT EDIT. Run `npm run design:sync`. -->

# Headroom — Design System

> Sources: BLU-006 v1.0.0, BLU-004 v1.2.1. Tokens live in `src/styles/globals.css` and `src/lib/viz/tokens.ts`.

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

## 7. Theming, Design System & Data Visualization

### 7.1 Color Tokens (CSS variables; light and dark are both **selected** values, not an automatic flip)

| Token | Light | Dark | Usage |
|:------|:------|:-----|:------|
| `--page` | `#f9f9f9` | `#0b0b0b` | Page plane |
| `--surface` | `#ffffff` | `#191919` | Cards, chart surface |
| `--text-primary` | `#191919` | `#efefef` | Body, values |
| `--text-secondary` | `#666666` | `#9c9c9c` | Labels, axis ticks, legends |
| `--border` | `rgba(11,11,11,0.10)` | `rgba(255,255,255,0.10)` | Hairlines |
| `--primary` | `#1b64be` | `#338ced` | Buttons, links, focus ring |
| `--destructive` | `#c62828` | `#f97066` | Delete actions, error text (≥ 4.5:1; EVO-003) |
| `--destructive-foreground` | `#ffffff` | `#191919` | Label on a filled destructive button |
| `--grid` / `--axis` | `#e7e7e7` / `#c2c2c2` | `#303030` / `#474747` | Chart chrome |

The theme follows the OS by default and can be overridden in Settings with a `data-theme` attribute.

### 7.2 Chart Palette (validated; do not alter without re-running the validator)

**Categorical series, in fixed slot order:**

| Slot | Light | Dark |
|:-----|:------|:-----|
| 1 | `#257de0` | `#338ced` |
| 2 | `#f47230` | `#e76624` |
| 3 | `#00b894` | `#00a888` |
| 4 | `#f2a600` | `#d28e05` |
| 5 | `#ee7fac` | `#e24d8b` |
| 6 | `#008a17` | `#0aac23` |
| 7 | `#6a4ce2` | `#9887ef` |
| 8 | `#ec4647` | `#eb6263` |

- **Validation (2026-12-09, dataviz validator):** all checks pass in both modes. Worst adjacent CVD ΔE 11.8 light / 10.1 dark.
- **Light-mode contrast:** slots 2, 3, 4, and 5 are below 3:1 on white, so **every categorical chart must have visible direct labels or the table view** (relief rule).

**Other color roles:**
- **Sequential:** blue ramp `#cce3fd` → `#0e3d7e` (single hue).
- **Meter:** fill and track use tints of categorical slot 1 in both themes, because the ramp's dark end (`#0e3d7e`) fails 3:1 against the dark surface (EVO-008).
- **Emphasis:** one hue (slot 1) plus de-emphasis gray `#c2c2c2` / `#474747`.
- **Status (reserved; never a series color; always icon + label):**

| Status | Color | Icon | Used for |
|:-------|:------|:-----|:---------|
| Good | `#0aac23` | check | On track |
| Warning | `#fbb315` | alert-triangle | ≥ 80% of a budget |
| Serious | `#f18a59` | — | — |
| Critical | `#dc3c3d` | octagon-x | Over budget, negative STS |

**Income and expense are NOT green and red.** Status colors are reserved for state, so income vs. expense uses categorical slots 1 and 2 and is always labeled.

**Color follows the entity, never its rank.** Category → slot assignment is fixed per chart response, in the API's series order (largest total over the selected range first, "Other" last in a neutral gray). Hiding a series through its legend never repaints the others.

### 7.3 Chart Form per View (fixed; deviations need an EVO)

| View | Data job | Form | Color |
|:-----|:---------|:-----|:------|
| Dashboard: Safe-to-Spend | Single headline value | **Hero figure** (≥ 48 px) + "$59/day" + pace label + **meter** of flexible spent vs. pool | Meter track in the blue ramp; Critical status when negative |
| Dashboard: Net worth | Current value + trend | **Stat tile**: value, delta vs. last month, 12-point sparkline | Slot 1 |
| Budget lines, spending limits, goals | Ratio against own limit, per row | **Meter list** (name · bar · "$412 of $500"), aligned bars | Blue ramp; warning/over rows add the status icon + label |
| Spending by category (month) | Compare parts, rank | **Ranked horizontal bars**, largest first, with a budget marker tick per bar | One hue (slot 1) |
| Month-over-month | Split changing over time | **Stacked columns**, top 6 categories + Other (≤ 7 series) | Categorical slots 1–6, Other gray; legend + direct labels on the last column |
| Year-over-year | This year vs. last | **Grouped columns** (emphasis): current year slot 1, prior year gray | Emphasis |
| Income vs. expense | Two measures, same unit | **Grouped columns** (income slot 1, expense slot 2) + **net line** in primary ink on the **same single axis** | Categorical; never a dual axis |
| 50/30/20 lens | Split changing over time vs. target | **100% stacked columns** (needs/wants/savings = slots 1/2/3) with target reference ticks | Categorical; legend + direct labels |
| Net worth history | Trend | **Area** (single series) with a toggle to a 2-line assets vs. liabilities view | Slot 1 (area) / slots 1–2 (lines) |

### 7.4 Mark and Interaction Specs (enforced by `components/charts`)

**Marks:**
- Bars: thin, 4 px rounded data ends anchored at the baseline, 2 px surface gap between adjacent bars and stacked segments.
- Lines: 2 px, markers ≥ 8 px.
- Gridlines: recessive hairlines. Y-axis money ticks are abbreviated (`$1.2k`) with tabular figures.

**Hover (default for every chart):**
- Line/area: crosshair plus a tooltip listing every series at that x.
- Bars: per-mark tooltip. Hit targets are larger than the mark.
- Tooltips show exact formatted money.

**Legend and labels:**
- A legend whenever there are two or more series; a single series is named by the title.
- Direct labels are selective (end of line, last column); never a number on every point.

**Table and keyboard:**
- Every chart's `ChartFrame` has a **"View as table"** toggle that renders the same data as an accessible `<table>`. This satisfies the relief rule and screen-reader access.
- Charts are focusable. Arrow keys move between data points and announce values via an `aria-live` region.

**Filters and motion:**
- Filters (month range, categories) sit in one row above the charts and live in URL params.
- `prefers-reduced-motion` disables chart animation.

### 7.5 Typography

System sans (`system-ui, -apple-system, "Segoe UI", sans-serif`) everywhere, including hero figures. Tables and axes use `font-variant-numeric: tabular-nums`.

| Scale | Size / weight | Usage |
|:------|:--------------|:------|
| `hero` | 3rem / 700 | STS figure |
| `heading-xl` | 1.875rem / 700 | Page titles |
| `heading-md` | 1.25rem / 600 | Card and section titles |
| `body` | 1rem / 400 | Default |
| `small` | 0.875rem / 400 | Labels, captions, axis |
