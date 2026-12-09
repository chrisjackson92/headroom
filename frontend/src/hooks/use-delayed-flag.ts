/**
 * Returns `true` only after `active` has stayed true for `delayMs`. Used to show loading
 * skeletons after 300 ms, so fast responses never flash a skeleton (BLU-006 §6).
 *
 * @example
 * ```ts
 * const showSkeleton = useDelayedFlag(query.isPending, 300);
 * ```
 */
import { useEffect, useState } from "react";

export function useDelayedFlag(active: boolean, delayMs: number): boolean {
  const [elapsed, setElapsed] = useState(false);

  useEffect(() => {
    if (!active) return undefined;
    const timer = window.setTimeout(() => {
      setElapsed(true);
    }, delayMs);
    return () => {
      window.clearTimeout(timer);
      setElapsed(false);
    };
  }, [active, delayMs]);

  return active && elapsed;
}
