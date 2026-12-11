/**
 * Full-page loading placeholder for the very first load: the router's `HydrateFallback` and the
 * auth bootstrap (BLU-004 §1.2, §4.2).
 *
 * **Design decisions:**
 * - Skeleton shapes appear only after 300 ms, so a fast load never flashes them (BLU-006 §6).
 * - The wrapper is a polite `role="status"` region with `aria-busy`, and always carries the
 *   words "Loading", so assistive technology is told even while the shapes are hidden.
 * - It is not a `<main>` and has no `<h1>`: it is replaced as a whole by the real page.
 *
 * Used by: `AuthProvider`, `routes/router.tsx` (`HydrateFallback`).
 *
 * @example
 * ```tsx
 * if (query.isPending) return <FullPageSkeleton />;
 * ```
 */
import { Skeleton } from "@/components/ui/skeleton";
import { useDelayedFlag } from "@/hooks/use-delayed-flag";

const SKELETON_DELAY_MS = 300;

export function FullPageSkeleton() {
  const showShapes = useDelayedFlag(true, SKELETON_DELAY_MS);
  return (
    <div
      role="status"
      aria-busy="true"
      className="mx-auto flex min-h-dvh w-full max-w-[720px] flex-col gap-4 p-4 md:p-8"
      data-testid="full-page-skeleton"
    >
      <p className="sr-only">Loading</p>
      {showShapes && (
        <>
          <Skeleton className="h-8 w-1/3" />
          <Skeleton className="h-40 w-full" />
          <Skeleton className="h-10 w-1/2" />
        </>
      )}
    </div>
  );
}
