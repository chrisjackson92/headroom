/**
 * Every BLU-004 §6.1 route with its page heading: the single source for page titles, the router
 * tests and the Playwright route sweep.
 *
 * `sample` is a concrete URL for parameterised paths (used by tests). Headings follow BLU-006 §5
 * (sentence case, glossary terms: a "connection" is a "Linked account" in the UI).
 */
export type RouteArea = "public" | "app" | "admin";

export interface PageEntry {
  readonly path: string;
  readonly title: string;
  readonly area: RouteArea;
  readonly sample?: string;
}

export const PAGES = {
  landing: { path: "/", title: "Headroom", area: "public" },
  login: { path: "/login", title: "Sign in", area: "public" },
  loginMfa: { path: "/login/mfa", title: "Enter your security code", area: "public" },
  register: { path: "/register", title: "Create your account", area: "public" },
  confirmEmail: { path: "/confirm-email", title: "Confirm your email", area: "public" },
  forgotPassword: { path: "/forgot-password", title: "Reset your password", area: "public" },
  resetPassword: { path: "/reset-password", title: "Choose a new password", area: "public" },
  privacy: { path: "/privacy", title: "Privacy policy", area: "public" },

  dashboard: { path: "/dashboard", title: "Dashboard", area: "app" },
  accounts: { path: "/accounts", title: "Accounts", area: "app" },
  accountDetail: {
    path: "/accounts/:id",
    title: "Account",
    area: "app",
    sample: "/accounts/0193f1b2-7c4e-7a10-8000-000000000001",
  },
  transactions: { path: "/transactions", title: "Transactions", area: "app" },
  budgetSetup: { path: "/budget/setup", title: "Set up your budget", area: "app" },
  budget: { path: "/budget/:month?", title: "Budget", area: "app", sample: "/budget/2026-12" },
  goals: { path: "/goals", title: "Goals", area: "app" },
  goalDetail: {
    path: "/goals/:id",
    title: "Goal",
    area: "app",
    sample: "/goals/0193f1b2-7c4e-7a10-8000-000000000002",
  },
  recurring: { path: "/recurring", title: "Recurring", area: "app" },
  reports: { path: "/reports", title: "Reports", area: "app" },
  settingsProfile: { path: "/settings/profile", title: "Profile", area: "app" },
  settingsSecurity: { path: "/settings/security", title: "Security", area: "app" },
  settingsConnections: { path: "/settings/connections", title: "Linked accounts", area: "app" },
  settingsCategories: { path: "/settings/categories", title: "Categories", area: "app" },
  settingsRules: { path: "/settings/rules", title: "Rules", area: "app" },

  admin: { path: "/admin", title: "Admin", area: "admin" },
} as const satisfies Record<string, PageEntry>;

export type PageKey = keyof typeof PAGES;

export const NOT_FOUND_TITLE = "Page not found";

/** A concrete URL for each page (the sample for parameterised paths). */
export function pageUrl(page: PageEntry): string {
  return page.sample ?? page.path;
}

/** All pages as a list, in declaration order. */
export const PAGE_LIST: readonly PageEntry[] = Object.values(PAGES);
