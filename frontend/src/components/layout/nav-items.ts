/**
 * Navigation model for the sidebar and the mobile tab bar (BLU-006 §8).
 *
 * - Desktop sidebar: Dashboard · Transactions · Budget · Goals · Reports · Accounts · Recurring,
 *   then Settings at the bottom.
 * - Mobile bottom bar (≤ 5 items, Hick's law): Dashboard · Transactions · Budget · Reports · More
 *   (Accounts, Goals, Recurring, Settings).
 */
import {
  ArrowLeftRight,
  ChartColumn,
  Landmark,
  LayoutDashboard,
  type LucideIcon,
  PiggyBank,
  Repeat,
  Settings,
  Target,
} from "lucide-react";

import { PAGES } from "@/routes/route-manifest";

export interface NavItem {
  readonly label: string;
  readonly to: string;
  readonly icon: LucideIcon;
  readonly testId: string;
}

const DASHBOARD: NavItem = {
  label: "Dashboard",
  to: PAGES.dashboard.path,
  icon: LayoutDashboard,
  testId: "nav-dashboard",
};
const TRANSACTIONS: NavItem = {
  label: "Transactions",
  to: PAGES.transactions.path,
  icon: ArrowLeftRight,
  testId: "nav-transactions",
};
const BUDGET: NavItem = { label: "Budget", to: "/budget", icon: PiggyBank, testId: "nav-budget" };
const GOALS: NavItem = { label: "Goals", to: PAGES.goals.path, icon: Target, testId: "nav-goals" };
const REPORTS: NavItem = {
  label: "Reports",
  to: PAGES.reports.path,
  icon: ChartColumn,
  testId: "nav-reports",
};
const ACCOUNTS: NavItem = {
  label: "Accounts",
  to: PAGES.accounts.path,
  icon: Landmark,
  testId: "nav-accounts",
};
const RECURRING: NavItem = {
  label: "Recurring",
  to: PAGES.recurring.path,
  icon: Repeat,
  testId: "nav-recurring",
};
const SETTINGS: NavItem = {
  label: "Settings",
  to: PAGES.settingsProfile.path,
  icon: Settings,
  testId: "nav-settings",
};

export const SIDEBAR_ITEMS = [
  DASHBOARD,
  TRANSACTIONS,
  BUDGET,
  GOALS,
  REPORTS,
  ACCOUNTS,
  RECURRING,
] as const;
export const SIDEBAR_FOOTER_ITEMS = [SETTINGS] as const;

export const TAB_BAR_ITEMS = [DASHBOARD, TRANSACTIONS, BUDGET, REPORTS] as const;
export const TAB_BAR_MORE_ITEMS = [ACCOUNTS, GOALS, RECURRING, SETTINGS] as const;
