/**
 * Categories (CON-002 §6). Placeholder until its feature sprint (SPR-001-FE T-013).
 * Route: `PAGES.settingsCategories` in route-manifest.ts (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { PlaceholderPage } from "@/components/layout/placeholder-page";
import { PAGES } from "@/routes/route-manifest";

export function Component() {
  return <PlaceholderPage page={PAGES.settingsCategories} />;
}
