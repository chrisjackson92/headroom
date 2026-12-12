/**
 * Lets Recharts draw under jsdom. jsdom has no layout, so a measured container is 0 × 0 and
 * Recharts draws nothing. Without a `ResizeObserver` it keeps `initialDimension`, which
 * `ChartCanvas` sets, so tests see real marks.
 *
 * Call once at the top of a chart test file.
 *
 * @example
 * ```ts
 * installChartLayout();
 * ```
 */
import { afterEach, beforeEach, vi } from "vitest";

export function installChartLayout(): void {
  beforeEach(() => {
    vi.stubGlobal("ResizeObserver", undefined);
    // Reduced motion also switches chart animation off, so marks are fully drawn at once.
    vi.spyOn(window, "matchMedia").mockImplementation(
      (query) =>
        ({
          matches: query.includes("prefers-reduced-motion"),
          media: query,
          addEventListener: () => undefined,
          removeEventListener: () => undefined,
        }) as unknown as MediaQueryList,
    );
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });
}
