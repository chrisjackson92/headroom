/**
 * Mobile bottom tab bar (< 768 px): four destinations plus "More" (BLU-006 §8, Hick's law).
 *
 * **Design decisions:**
 * - Targets are ≥ 44 × 44 px on touch layouts (BLU-006 §3, Apple HIG / M3).
 * - Respects `env(safe-area-inset-bottom)` so the bar clears the home indicator.
 * - "More" is a menu button (Radix DropdownMenu: keyboard and screen-reader support built in).
 * - Placed after `<main>` in the DOM so tab order follows visual order (bar is at the bottom).
 *
 * Used by: `AppShell`.
 *
 * @example
 * ```tsx
 * <MobileTabBar />
 * ```
 */
import { Ellipsis } from "lucide-react";
import { Link, NavLink } from "react-router";

import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { cn } from "@/lib/cn";

import { type NavItem, TAB_BAR_ITEMS, TAB_BAR_MORE_ITEMS } from "./nav-items";

const TAB_CLASS =
  "flex min-h-11 min-w-11 flex-1 flex-col items-center justify-center gap-0.5 rounded-md " +
  "px-1 py-1 text-xs";

function TabLink({ item }: { item: NavItem }) {
  const Icon = item.icon;
  return (
    <li className="flex flex-1">
      <NavLink
        to={item.to}
        className={({ isActive }) =>
          cn(
            TAB_CLASS,
            "text-text-secondary",
            isActive && "font-semibold text-primary underline underline-offset-4",
          )
        }
        data-testid={`tab-${item.testId}`}
      >
        <Icon aria-hidden="true" className="size-5" />
        {item.label}
      </NavLink>
    </li>
  );
}

export function MobileTabBar() {
  return (
    <nav
      aria-label="Main"
      className="fixed inset-x-0 bottom-0 z-30 border-t bg-surface pb-[env(safe-area-inset-bottom)]
                 md:hidden"
      data-testid="mobile-tab-bar"
    >
      <ul className="flex h-(--tabbar-height) items-stretch px-2">
        {TAB_BAR_ITEMS.map((item) => (
          <TabLink key={item.to} item={item} />
        ))}
        <li className="flex flex-1">
          <DropdownMenu>
            <DropdownMenuTrigger
              className={cn(TAB_CLASS, "text-text-secondary")}
              data-testid="tab-more"
            >
              <Ellipsis aria-hidden="true" className="size-5" />
              More
            </DropdownMenuTrigger>
            <DropdownMenuContent side="top" align="end" data-testid="tab-more-menu">
              {TAB_BAR_MORE_ITEMS.map((item) => (
                <DropdownMenuItem key={item.to} asChild className="min-h-11">
                  <Link to={item.to} data-testid={`more-${item.testId}`}>
                    <item.icon aria-hidden="true" />
                    {item.label}
                  </Link>
                </DropdownMenuItem>
              ))}
            </DropdownMenuContent>
          </DropdownMenu>
        </li>
      </ul>
    </nav>
  );
}
