/**
 * User menu in the top bar: who is signed in, a link to Settings, and Sign out.
 *
 * **Design decisions:**
 * - Sign out goes through `useAuth().signOut`, which always ends the client session even when
 *   the server call fails.
 * - The trigger's accessible name includes the display name so it is not an anonymous icon.
 *
 * Used by: `TopBar`.
 */
import { UserRound } from "lucide-react";
import { Link } from "react-router";

import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { useAuth } from "@/hooks/use-auth";
import { PAGES } from "@/routes/route-manifest";

export function UserMenu() {
  const { me, signOut } = useAuth();
  if (!me) return null;
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button
          variant="ghost"
          className="min-h-11 gap-2"
          aria-label={`Account menu for ${me.displayName}`}
          data-testid="user-menu-trigger"
        >
          <UserRound aria-hidden="true" className="size-5" />
          <span className="max-w-32 truncate max-md:hidden">{me.displayName}</span>
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" data-testid="user-menu">
        <DropdownMenuLabel className="font-normal">
          <span className="block truncate">{me.displayName}</span>
          <span className="block truncate text-text-secondary">{me.email}</span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild>
          <Link to={PAGES.settingsProfile.path}>Settings</Link>
        </DropdownMenuItem>
        <DropdownMenuItem
          onSelect={() => {
            void signOut();
          }}
          data-testid="user-menu-signout"
        >
          Sign out
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
