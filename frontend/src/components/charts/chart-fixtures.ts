/**
 * Sample data shared by the chart tests and stories. Values are invented; they only exercise the
 * components (the real figures always come from the API).
 */
import { formatMoney } from "@/lib/money";

import type { ChartRow, ChartSeries, ValueFormatter } from "./series";

/** Full-precision money, as tooltips and tables show it. */
export const formatSeriesMoney: ValueFormatter = (value) => formatMoney(value);

const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"] as const;

export const NET_WORTH_SERIES: ChartSeries[] = [{ key: "netWorth", label: "Net worth" }];

export const ASSET_SERIES: ChartSeries[] = [
  { key: "assets", label: "Assets" },
  { key: "liabilities", label: "Liabilities" },
];

/** Six monthly points, assets rising and liabilities falling. */
export const ASSET_ROWS: ChartRow[] = MONTHS.map((month, index) => ({
  id: `2026-0${String(index + 1)}`,
  label: month,
  fullLabel: `${month} 2026`,
  values: {
    assets: 50000 + index * 1200,
    liabilities: 21000 - index * 500,
    netWorth: 29000 + index * 1700,
  },
}));

export const CATEGORY_SERIES: ChartSeries[] = [
  { key: "housing", label: "Housing" },
  { key: "food", label: "Food" },
  { key: "transport", label: "Transport" },
  { key: "other", label: "Other", tone: "muted" },
];

export const CATEGORY_ROWS: ChartRow[] = MONTHS.map((month, index) => ({
  id: `2026-0${String(index + 1)}`,
  label: month,
  fullLabel: `${month} 2026`,
  values: { housing: 1800, food: 600 + index * 20, transport: 240, other: 310 },
}));

export const LONG_LABEL_ROWS: ChartRow[] = [
  {
    id: "a",
    label: "Restaurants, coffee shops and other places to eat out",
    values: { spent: 640, budget: 500 },
  },
  { id: "b", label: "Groceries", values: { spent: 410, budget: 450 } },
  {
    id: "c",
    label: "Subscriptions and memberships of every kind",
    values: { spent: 95, budget: 100 },
  },
];

export const RANKED_SERIES: ChartSeries[] = [
  { key: "spent", label: "Spent" },
  { key: "budget", label: "Budget", tone: "ink" },
];

export const RANKED_ROWS: ChartRow[] = [
  { id: "housing", label: "Housing", values: { spent: 1800, budget: 1800 } },
  { id: "food", label: "Food", values: { spent: 640, budget: 500 } },
  { id: "transport", label: "Transport", values: { spent: 240, budget: 300 } },
];

export const INCOME_SERIES: ChartSeries[] = [
  { key: "income", label: "Income" },
  { key: "expense", label: "Expense" },
  { key: "net", label: "Net", tone: "ink" },
];

export const INCOME_ROWS: ChartRow[] = MONTHS.map((month, index) => ({
  id: `2026-0${String(index + 1)}`,
  label: month,
  values: { income: 5200, expense: 4300 + index * 100, net: 900 - index * 100 },
}));

export const YEAR_SERIES: ChartSeries[] = [
  { key: "current", label: "2026" },
  { key: "prior", label: "2025", tone: "muted" },
];
