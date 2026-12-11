/**
 * Goals, sinking funds and spending limits (CON-002 §9). Placeholder until its feature sprint (SPR-001-FE T-013).
 * Route: `PAGES.goals` in route-manifest.ts (BLU-004 §6.1). Lazily loaded by `routes/router.tsx`.
 */
import { PlaceholderPage } from "@/components/layout/placeholder-page";
import { PAGES } from "@/routes/route-manifest";

export function Component() {
  return <PlaceholderPage page={PAGES.goals} />;
}
