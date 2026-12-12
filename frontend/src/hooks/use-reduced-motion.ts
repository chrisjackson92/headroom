/**
 * True while the user prefers reduced motion (BLU-006 §9). Charts turn their animation off.
 *
 * @example
 * ```tsx
 * const reduced = useReducedMotion();
 * <Line isAnimationActive={!reduced} />
 * ```
 */
import { useEffect, useState } from "react";

const QUERY = "(prefers-reduced-motion: reduce)";

export function useReducedMotion(): boolean {
  const [reduced, setReduced] = useState(() => window.matchMedia(QUERY).matches);
  useEffect(() => {
    const media = window.matchMedia(QUERY);
    const onChange = (event: MediaQueryListEvent) => {
      setReduced(event.matches);
    };
    media.addEventListener("change", onChange);
    return () => {
      media.removeEventListener("change", onChange);
    };
  }, []);
  return reduced;
}
