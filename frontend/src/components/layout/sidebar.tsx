/**
 * Desktop navigation (≥ 768 px): primary items, then Settings at the bottom (BLU-006 §8).
 *
 * **Design decisions:**
 * - `NavLink` sets `aria-current="page"` on the active item; the active style is also not
 *   colour-only (weight + tint; a side bar on a rounded item is an Impeccable `side-tab` finding).
 * - Hidden below `md`, where `MobileTabBar` takes over (BLU-004 §6.2).
 *
 * Used by: `AppShell`.
 *
 * @example
 * ```tsx
 * <Sidebar />
 * ```
 */
import { Link, NavLink } from "react-router";

import { cn } from "@/lib/cn";
import { PAGES } from "@/routes/route-manifest";

import { type NavItem, SIDEBAR_FOOTER_ITEMS, SIDEBAR_ITEMS } from "./nav-items";
import { APP_NAME } from "./page-header";

function SidebarLink({ item }: { item: NavItem }) {
  const Icon = item.icon;
  return (
    <li>
      <NavLink
        to={item.to}
        className={({ isActive }) =>
          cn(
            "flex min-h-11 items-center gap-3 rounded-md px-3",
            "text-text-secondary hover:bg-accent hover:text-text-primary",
            isActive && "bg-accent font-semibold text-text-primary",
          )
        }
        data-testid={item.testId}
      >
        <Icon aria-hidden="true" className="size-5" />
        {item.label}
      </NavLink>
    </li>
  );
}

export function Sidebar() {
  return (
    <aside
      className="sticky top-0 hidden h-dvh w-60 shrink-0 flex-col border-r bg-surface p-4
                 md:flex"
      data-testid="sidebar"
    >
      <Link
        to={PAGES.dashboard.path}
        className="mb-6 rounded-md px-3 py-2 text-heading-md text-text-primary"
        data-testid="sidebar-brand"
      >
        {APP_NAME}
      </Link>
      <nav aria-label="Main" className="flex flex-1 flex-col justify-between">
        <ul className="flex flex-col gap-1">
          {SIDEBAR_ITEMS.map((item) => (
            <SidebarLink key={item.to} item={item} />
          ))}
        </ul>
        <ul className="flex flex-col gap-1">
          {SIDEBAR_FOOTER_ITEMS.map((item) => (
            <SidebarLink key={item.to} item={item} />
          ))}
        </ul>
      </nav>
    </aside>
  );
}
