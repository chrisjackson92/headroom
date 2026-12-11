/**
 * Route tree for every BLU-004 §6.1 route (BLU-004 §6.2 layout hierarchy).
 *
 * Reading guide:
 * - `RootLayout`      — route focus management + scroll restoration for all pages.
 * - Public branch     — `PublicLayout` → landing, sign-in, account flows, privacy, not-found.
 * - App branch        — `RequireAuth` → `AppShell` → app pages; `RequireAdmin` → admin.
 * - Every route has its own `ErrorBoundary` (BLU-004 §8) and is lazily loaded.
 *
 * Design decisions:
 * - Route objects are exported (`routes`) so tests mount them in a memory router.
 * - `/budget/setup` is a static segment, so React Router ranks it above `/budget/:month?`.
 */
import type { ComponentType } from "react";
import { Navigate, Outlet, type RouteObject, ScrollRestoration } from "react-router";

import { AppShell } from "@/components/layout/app-shell";
import { FullPageSkeleton } from "@/components/layout/full-page-skeleton";
import { PublicLayout } from "@/components/layout/public-layout";
import { useRouteFocus } from "@/hooks/use-route-focus";

import { RequireAdmin, RequireAuth } from "./guards";
import { PAGES } from "./route-manifest";
import { RootError, RouteError } from "./route-error";

type LazyModule = () => Promise<{ Component: ComponentType }>;

/** A lazily loaded page with its own error boundary. Paths are relative to the parent. */
function page(path: string, load: LazyModule): RouteObject {
  return { path, lazy: load, ErrorBoundary: RouteError };
}

function RootLayout() {
  useRouteFocus();
  return (
    <>
      <Outlet />
      <ScrollRestoration />
    </>
  );
}

const publicRoutes: RouteObject[] = [
  { index: true, lazy: () => import("./public/landing"), ErrorBoundary: RouteError },
  page("login", () => import("./public/login")),
  page("login/mfa", () => import("./public/login-mfa")),
  page("register", () => import("./public/register")),
  page("confirm-email", () => import("./public/confirm-email")),
  page("forgot-password", () => import("./public/forgot-password")),
  page("reset-password", () => import("./public/reset-password")),
  page("privacy", () => import("./public/privacy")),
  page("*", () => import("./not-found")),
];

const appRoutes: RouteObject[] = [
  page("dashboard", () => import("./app/dashboard")),
  page("accounts", () => import("./app/accounts")),
  page("accounts/:id", () => import("./app/account-detail")),
  page("transactions", () => import("./app/transactions")),
  page("budget/setup", () => import("./app/budget-setup")),
  page("budget/:month?", () => import("./app/budget")),
  page("goals", () => import("./app/goals")),
  page("goals/:id", () => import("./app/goal-detail")),
  page("recurring", () => import("./app/recurring")),
  page("reports", () => import("./app/reports")),
  {
    path: "settings",
    ErrorBoundary: RouteError,
    children: [
      { index: true, element: <Navigate to={PAGES.settingsProfile.path} replace /> },
      page("profile", () => import("./app/settings/profile")),
      page("security", () => import("./app/settings/security")),
      page("connections", () => import("./app/settings/connections")),
      page("categories", () => import("./app/settings/categories")),
      page("rules", () => import("./app/settings/rules")),
    ],
  },
  {
    Component: RequireAdmin,
    ErrorBoundary: RouteError,
    children: [page("admin", () => import("./app/admin"))],
  },
];

export const routes: RouteObject[] = [
  {
    Component: RootLayout,
    ErrorBoundary: RootError,
    // Shown while the first lazy route module loads (React Router needs one for lazy routes).
    HydrateFallback: FullPageSkeleton,
    children: [
      { path: "/", Component: PublicLayout, ErrorBoundary: RootError, children: publicRoutes },
      {
        path: "/",
        Component: RequireAuth,
        ErrorBoundary: RootError,
        children: [{ Component: AppShell, ErrorBoundary: RootError, children: appRoutes }],
      },
    ],
  },
];
