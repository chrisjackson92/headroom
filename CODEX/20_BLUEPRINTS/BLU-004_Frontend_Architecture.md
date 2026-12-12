---
id: BLU-004
title: "Frontend Architecture Blueprint — Headroom"
type: reference
status: APPROVED
owner: architect
agents: [developer, tester]
tags: [architecture, frontend, dataviz, accessibility]
related: [PRJ-001, BLU-003, BLU-005, BLU-006, CON-001, CON-002, GOV-003, EVO-002]
created: 2026-12-09
updated: 2026-12-12
version: 1.2.1
---

> **BLUF:** The frontend is a **Vite + React 19 + TypeScript (strict) single-page app**, built into the API container and served from the same origin (GOV-008 A-1).
> - **Server data:** TanStack Query owns it, and **API types are generated from OpenAPI**, never hand-written.
> - **Calculations:** the frontend never does financial math; it formats what the API computes.
> - **Charts:** Recharts, following a validated, colorblind-safe palette and a fixed chart-form table. Every chart has a tooltip, a legend (two or more series), and a "View as table" toggle.
> - **Quality bar:** WCAG 2.1 AA, checked by axe in Playwright.

# Frontend Architecture Blueprint

> **APPROVED by the Human on 2026-12-09.**

> **"The server computes. Hooks fetch. Components render. Types are generated, never hand-written."**

---

## 1. Overview

### 1.1 Design Decisions

| Decision | Choice | Rationale |
|:---------|:-------|:----------|
| Build / framework | **Vite 7 + React 19**, client-side SPA | Static build served by ASP.NET Core (same origin); no SSR needed for an authenticated app |
| Language | TypeScript 5.x, `strict`, `noUncheckedIndexedAccess`, `exactOptionalPropertyTypes` | Generated API types are only useful if they're enforced |
| Routing | **React Router 7** (library/data mode, `createBrowserRouter`) with route-level `lazy()` | Mature; code-splitting per route |
| Server state | **TanStack Query v5** | Caching, invalidation, retries, loading/error states |
| Client state | React Context only (theme, demo banner); **URL search params** for filters, month, and tabs | No global store needed; shareable and back-button-friendly views |
| API client | **openapi-typescript** (codegen) + **openapi-fetch** | Zero hand-written DTOs; compile errors on contract drift |
| Forms | React Hook Form + Zod (`@hookform/resolvers`) | Client-side UX validation; **server 422 is authoritative** and mapped onto fields |
| UI kit | **shadcn/ui** (Radix primitives, copied into the repo) + Tailwind CSS v4 | Accessible primitives, owned code, consistent tokens |
| Charts | **Recharts** + a thin `components/charts` wrapper that enforces BLU-004 §7 | Declarative React charts; the wrapper prevents per-chart drift |
| Plaid | `react-plaid-link` | Official Link SDK wrapper |
| Dates | `date-fns` + helpers in `lib/dates.ts`. **`Date`/`Month` strings are parsed as local calendar values, never `new Date("YYYY-MM-DD")`** (that parses as UTC and shifts a day west of Greenwich) | Off-by-one-day bugs are the #1 finance-UI bug |
| Money | `Intl.NumberFormat("en-US", { style: "currency", currency: "USD" })` via `formatMoney()`; tabular figures in tables | Display only |
| Testing | Vitest + Testing Library + MSW (unit/integration); Playwright + `@axe-core/playwright` (E2E, a11y) | |
| Lint/format | ESLint (typescript-eslint strict, jsx-a11y, react-hooks), Prettier | GOV-003 |

### 1.2 Rendering Model

Client-rendered SPA.
- **First load:** `index.html` → `main.tsx` → `GET /api/auth/csrf` and `GET /api/auth/me`, in parallel. The router renders the public or app shell based on `me`.
- **Each route** is a lazily loaded module.
- **Data:** fetched by Query hooks inside the route, with skeletons while loading; no route loaders block navigation.

---

## 2. Project Structure

```
frontend/
├── index.html
├── vite.config.ts               # dev proxy: /api → http://localhost:5080; build → ../backend/src/Headroom.Api/wwwroot (CI copies in Docker)
├── src/
│   ├── main.tsx                 # QueryClient, Router, ThemeProvider
│   ├── routes/                  # one folder per route; each exports a lazy Component
│   │   ├── public/              # landing, login, login-mfa, register, confirm-email, forgot/reset-password, privacy
│   │   └── app/                 # dashboard, accounts, transactions, budget, budget-setup, goals, recurring, reports, settings/*, admin
│   ├── components/
│   │   ├── ui/                  # shadcn primitives (button, input, dialog, table, toast, …)
│   │   ├── layout/              # AppShell, Sidebar, TopBar, DemoBanner, PageHeader
│   │   ├── charts/              # ChartFrame, HeroFigure, StatTile, Meter, MeterList, RankedBars, StackedColumns, GroupedColumns, TrendLine, TrendArea, ChartTable, ChartLegend
│   │   └── domain/              # MoneyText, CategoryPicker, AccountBadge, TransactionRow, BudgetLine, GoalCard, PlaidLinkButton, …
│   ├── hooks/api/               # useDashboard, useTransactions, useBudgetMonth, useUpdateTransaction, … (one file per CON-002 group)
│   ├── lib/
│   │   ├── api/
│   │   │   ├── schema.d.ts      # GENERATED (npm run gen:api) — never edit
│   │   │   ├── client.ts        # openapi-fetch instance + CSRF + 401 middleware
│   │   │   ├── problem.ts       # Problem Details parsing → ApiError { status, code, fieldErrors }
│   │   │   └── query-keys.ts    # key factory (single source for invalidation)
│   │   ├── dates.ts  money.ts  cn.ts
│   │   └── viz/tokens.ts        # chart palette & mark constants (§7), mirrored from CSS vars
│   ├── styles/globals.css       # Tailwind v4 + design tokens (light/dark)
│   └── test/                    # MSW handlers (typed from schema.d.ts), render helpers, fixtures
├── e2e/                         # Playwright specs
└── package.json                 # scripts: dev, build, gen:api, test, test:e2e, lint, typecheck
```

---

## 3. API Client Strategy

### 3.1 Type Generation Pipeline

```
Backend DTOs (C# records) → Microsoft.AspNetCore.OpenApi → backend/openapi.json (committed)
    → openapi-typescript → frontend/src/lib/api/schema.d.ts (committed, generated)
    → openapi-fetch client → Query hooks → components
```

CI runs `gen:api` and fails on any diff (GOV-008 §6). If a needed field doesn't exist, the frontend developer raises an EVO; they never cast around the types.

### 3.2 Client Instance

```ts
// lib/api/client.ts
import createClient, { type Middleware } from "openapi-fetch";
import type { paths } from "./schema";

const csrf: Middleware = {
  onRequest({ request }) {
    if (request.method !== "GET") request.headers.set("X-XSRF-TOKEN", readCookie("XSRF-TOKEN") ?? "");
    return request;
  },
};
const unauthenticated: Middleware = {
  onResponse({ response }) {
    if (response.status === 401 && !location.pathname.startsWith("/login"))
      window.dispatchEvent(new CustomEvent("hr:unauthenticated"));   // AuthProvider clears cache, routes to /login?returnTo=
    return response;
  },
};
export const api = createClient<paths>({ baseUrl: "/", credentials: "same-origin" });
api.use(csrf, unauthenticated);
```

### 3.3 Query / Mutation Hook Pattern

```ts
// hooks/api/transactions.ts
export function useTransactions(filters: TransactionFilters) {
  return useInfiniteQuery({
    queryKey: qk.transactions.list(filters),
    initialPageParam: undefined as string | undefined,
    queryFn: async ({ pageParam, signal }) =>
      unwrap(await api.GET("/api/transactions", { params: { query: { ...filters, cursor: pageParam } }, signal })),
    getNextPageParam: (last) => last.nextCursor ?? undefined,
  });
}

export function useUpdateTransaction() {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async ({ id, body }: { id: string; body: UpdateTransactionRequest }) =>
      unwrap(await api.PATCH("/api/transactions/{id}", { params: { path: { id } }, body })),
    onSuccess: () => {
      // category changes ripple into budget, reports, dashboard: invalidate, never patch numbers locally
      qc.invalidateQueries({ queryKey: qk.transactions.all });
      qc.invalidateQueries({ queryKey: qk.budget.all });
      qc.invalidateQueries({ queryKey: qk.reports.all });
      qc.invalidateQueries({ queryKey: qk.dashboard });
    },
  });
}
```

**Rules:**
- `unwrap()` throws a typed `ApiError` built from the Problem Details body.
- **No optimistic updates to money figures.** Optimistic UI is allowed only for non-numeric toggles (e.g., `isHidden`).
- Query defaults: `staleTime` 30 s; `retry` 1 (never on 4xx); `refetchOnWindowFocus` true for the dashboard and budget.

---

## 4. Authentication Flow

### 4.1 Session Lifecycle (CON-001 §2)

```
1. Boot: GET /api/auth/csrf, then GET /api/auth/me. 200 → app shell; 401 → public routes.
2. Login: POST /api/auth/login → "signedIn" → set me in cache → navigate to returnTo or /dashboard
                               → "mfaRequired" → /login/mfa (code or recovery code)
3. The session cookie is HttpOnly. JavaScript never sees or stores any token. Nothing goes in localStorage except the theme preference.
4. Any 401 → "hr:unauthenticated" event → queryClient.clear() → /login?returnTo=<current> with notice "Your session ended."
5. Logout: POST /api/auth/logout → queryClient.clear() → /login.
6. After 3 consecutive failed logins in this browser tab, show the generic lockout hint (CON-001 §2.4). Never claim the account exists.
```

### 4.2 Route Protection

```tsx
function RequireAuth() {
  const me = useMe();                          // GET /api/auth/me
  const loc = useLocation();
  if (me.isPending) return <FullPageSkeleton />;
  if (!me.data) return <Navigate to={`/login?returnTo=${encodeURIComponent(loc.pathname + loc.search)}`} replace />;
  if (!me.data.budgetWizardCompleted && !loc.pathname.startsWith("/budget/setup") && !me.data.isDemo)
    return <Navigate to="/budget/setup" replace />;   // the first-run wizard is gated softly; it can be skipped
  return <AppShell><Outlet /></AppShell>;
}
function RequireAdmin() { const { data } = useMe(); return data?.isAdmin ? <Outlet /> : <NotFoundPage />; }
```

`returnTo` must be a same-origin relative path (validated) to prevent open redirects.

Session notices shown on `/login` or `/` after a redirect: `signed-out`, `idle`, `expired`, and `account-deleted` (after `DELETE /api/me` the user lands on `/` with a short confirmation, not on the sign-in page).

### 4.3 Plaid Link Flow

```
PlaidLinkButton(environment, connectionId?)
 1. POST /api/connections/link-token → linkToken
 2. usePlaidLink({ token, onSuccess, onExit }) → open()
 3. onSuccess(publicToken, metadata):
      POST /api/connections/exchange { publicToken, institutionId, institutionName, environment }
      with header Idempotency-Key = crypto.randomUUID() (created once per Link session)
    - 409 duplicate_connection → "You've already linked {institution}."
    - update mode (connectionId set) → POST /api/connections/{id}/reconnected instead
 4. Invalidate connections, accounts, dashboard; show "Importing transactions…" until the first sync lands (poll connections every 5 s, up to 2 min)
```

- **Sandbox UI:** shows the test-credential hint (`user_good` / `pass_good`).
- **Production linking:** shown only when `me.realLinkingEnabled && me.mfaEnabled`. Otherwise an explainer is shown.

---

## 5. Component Patterns

### 5.1 Data Boundary (every data component handles four states)

```tsx
export function GoalsList() {
  const q = useGoals();
  if (q.isPending) return <GoalsSkeleton data-testid="goals-loading" />;
  if (q.isError) return <ErrorState error={q.error} onRetry={q.refetch} data-testid="goals-error" />;
  if (q.data.length === 0) return <EmptyState title="No goals yet" action={<NewGoalButton />} data-testid="goals-empty" />;
  return (
    <ul aria-label="Savings goals" data-testid="goals-list">
      {q.data.map((g) => <GoalCard key={g.id} goal={g} />)}
    </ul>
  );
}
```

### 5.2 Forms (RHF + Zod, server errors mapped to fields)

```tsx
const schema = z.object({
  name: z.string().trim().min(1).max(80),
  targetAmount: z.coerce.number().positive().multipleOf(0.01),
  targetDate: z.string().date().nullable(),
});
export function GoalForm({ onDone }: { onDone(): void }) {
  const form = useForm<z.infer<typeof schema>>({ resolver: zodResolver(schema) });
  const create = useCreateGoal();
  const submit = form.handleSubmit(async (values) => {
    try { await create.mutateAsync(toRequest(values)); onDone(); }
    catch (e) { applyProblemToForm(e, form); }      // 422 fieldErrors → form.setError(path, …); others → toast
  });
  return (
    <form onSubmit={submit} noValidate data-testid="goal-form">
      <Field label="Goal name" {...form.register("name")} error={form.formState.errors.name} data-testid="goal-name" />
      {/* … */}
      <Button type="submit" loading={create.isPending} data-testid="goal-submit">Save goal</Button>
    </form>
  );
}
```

**Rules:**
- Every input has a visible `<label>`; errors are linked with `aria-describedby`.
- Every interactive element has a `data-testid` (GOV-003).
- Money inputs accept `1,234.56`, store as a number, and never use floats for totals.

---

## 6. Routing & Navigation

### 6.1 Route Map

| Route | Page | Auth | Main API (CON-002) |
|:------|:-----|:-----|:-------------------|
| `/` | Landing: value prop, screenshots, **"Try the demo"** | Public | `POST /auth/demo` |
| `/login`, `/login/mfa` | Sign in, MFA step | Public | §1 |
| `/register`, `/confirm-email`, `/forgot-password`, `/reset-password` | Account flows | Public | §1 |
| `/privacy` | Privacy policy (incl. IP logging disclosure) | Public | — |
| `/dashboard` | STS hero, net worth, budget status, upcoming, goals, alerts | App | §11 |
| `/accounts`, `/accounts/:id` | Accounts by type + net worth; account register | App | §4, §5 |
| `/transactions` | Filterable list, recategorize, create rule, bulk categorize, export | App | §5 |
| `/budget/:month?` | Budget month: summary, lens, lines by group, edit plan | App | §8 |
| `/budget/setup` | Starter wizard (BLU-005 §5) | App | §8 wizard, §7 |
| `/goals`, `/goals/:id` | Goals, sinking funds, spending limits | App | §9 |
| `/recurring` | Suggested / confirmed bills and income; next 30 days | App | §7 |
| `/reports?tab=` | `spending` · `trends` (MoM) · `yoy` · `income` · `lens` | App | §10 |
| `/settings/profile`, `/settings/security`, `/settings/connections`, `/settings/categories`, `/settings/rules` | Settings | App | §2, §3, §6 |
| `/admin` | Users (real-linking toggle), job runs | Admin | §13 |
| `*` | Not found | — | — |

### 6.2 Layout Hierarchy

```
Root (QueryClientProvider, ThemeProvider, Toaster)
├── PublicLayout (centered card)  → /, /login*, /register, /confirm-email, /forgot-password, /reset-password, /privacy
└── RequireAuth → AppShell (sidebar nav, top bar with sync status + user menu, DemoBanner if isDemo)
    ├── /dashboard … /settings/*
    └── RequireAdmin → /admin
```

- **Mobile (< 768 px):** the sidebar becomes a bottom tab bar (Dashboard, Transactions, Budget, Reports, More).
- **Accessibility:** a skip-to-content link; focus moves to the page `<h1>` on navigation.

---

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

---

## 8. Error Handling

| Level | Implementation |
|:------|:---------------|
| Global | Router `errorElement` + top-level ErrorBoundary: friendly page with `traceId` and "Reload" |
| Route | Each lazy route has its own `errorElement` so one broken page doesn't blank the app |
| Query | `ErrorState` with retry (§5.1). `502 provider_unavailable` → "Your bank is temporarily unavailable" |
| Form | 422 `fieldErrors` → inline; other codes → toast mapped by `code` |
| Domain codes | `connection_reauth_required` → Reconnect banner (Plaid update mode) · `duplicate_connection` → inline message · `mfa_required_for_action` → link to Security settings · `demo_restricted` → "Not available in the demo" · `rate_limited` → disable the control for `Retry-After` |
| Unauthenticated | §4.1 step 4 |

The UI never renders raw server `detail` for 5xx responses; it shows a generic message plus the `traceId`.

---

## 9. Testing Strategy

| What | Type | Tools | Target |
|:-----|:-----|:------|:-------|
| Components (charts, meters, forms, MoneyText) | Unit | Vitest + Testing Library | Every exported component; charts test the table view and legend presence |
| Hooks | Unit | Vitest + `renderHook` + MSW | Every hook; invalidation sets asserted |
| `lib/dates`, `lib/money`, `problem.ts` | Unit | Vitest | 100% (time zone edge cases: run under `TZ=America/Los_Angeles` and `TZ=Asia/Tokyo`) |
| Pages | Integration | Testing Library + MSW (handlers typed from `schema.d.ts`) | Loading, empty, error, and data states |
| Critical flows | E2E | Playwright against Docker Compose (API + Postgres + Mailpit) | Register → confirm (Mailpit) → login → MFA enroll; demo walkthrough; wizard; recategorize + rule; budget edit; lockout hint after failures |
| Plaid sandbox | E2E (nightly) | Playwright + Plaid Sandbox | Link `user_good`, transactions appear, disconnect |
| Accessibility | E2E | `@axe-core/playwright` on every route, light and dark | 0 serious/critical violations |
| Bundle | CI | `vite build` + size check | Initial JS ≤ 250 kB gzip; charts are lazy-loaded |

**Coverage:** ≥ 80% lines on `src/` (excluding `schema.d.ts` and shadcn `ui/`).

---

## 10. Compliance Checklist

- [x] Design decisions with rationale
- [x] Project structure
- [x] API client and hook patterns with code
- [x] Auth flow (cookie session, guard, MFA, Plaid Link)
- [x] Route map tied to CON-002
- [x] Theme tokens and a **validated** chart palette, form table, and mark specs
- [x] Error handling at all levels
- [x] Testing strategy incl. a11y and time zones
- [x] Human approval (2026-12-09)


---

## 11. Dependency Allowlist (EVO-002, GOV-003 §17)

Exact versions are pinned in `package.json` with a committed lockfile.

**Peers and companions (EVO-003):** `@types/*` for listed packages and required peer dependencies are pre-approved. Ratified: `@tanstack/eslint-plugin-query`, `eslint-plugin-storybook`, `@testing-library/dom`, `playwright`, `@vitest/browser`, `@vitest/browser-playwright`, `radix-ui`, and Impeccable's `@impeccable/cli-*` binaries. `tw-animate-css` is **not** approved: enter/exit keyframes (≤ 200 ms, off under reduced motion) are written in `globals.css`. BLU-006 §15 adds the design tooling (Impeccable, Storybook, Lighthouse CI). Anything else requires an EVO.

| Area | Packages |
|:-----|:---------|
| App | `react`, `react-dom`, `react-router`, `@tanstack/react-query`, `openapi-fetch`, `react-hook-form`, `zod`, `@hookform/resolvers`, `recharts`, `react-plaid-link`, `date-fns` |
| Styling & UI | `tailwindcss`, `@tailwindcss/vite`, Radix packages pulled in by shadcn/ui, `class-variance-authority`, `clsx`, `tailwind-merge`, `lucide-react`, `sonner` |
| Feature helpers | `qrcode.react` (TOTP enrollment QR; manual key entry stays available), `@tanstack/react-virtual` (transaction lists > 500 rows) |
| Build & lint | `vite`, `@vitejs/plugin-react`, `typescript`, `openapi-typescript`, `eslint`, `@eslint/js`, `typescript-eslint`, `eslint-plugin-react-hooks`, `eslint-plugin-jsx-a11y`, `globals`, `prettier` |
| Tests | `vitest`, `@vitest/coverage-v8`, `jsdom`, `@testing-library/react`, `@testing-library/user-event`, `@testing-library/jest-dom`, `msw`, `@playwright/test`, `@axe-core/playwright` |

---

> *"The server computes. Hooks fetch. Components render. Types are generated, never hand-written."*
