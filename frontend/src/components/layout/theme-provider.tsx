/**
 * Provides the light/dark theme: OS default plus an explicit `data-theme` override.
 *
 * **Design decisions:**
 * - `useSyncExternalStore` tracks the OS setting so a system switch repaints immediately.
 * - The `data-theme` attribute is applied in a layout effect to avoid a flash of the wrong
 *   theme after hydration of a stored override.
 *
 * Used by: `app.tsx` (root providers). Related: BLU-004 §7.1, `lib/theme.ts`.
 *
 * @example
 * ```tsx
 * <ThemeProvider>
 *   <App />
 * </ThemeProvider>
 * ```
 */
import { type ReactNode, useCallback, useLayoutEffect, useMemo, useState } from "react";
import { useSyncExternalStore } from "react";

import {
  applyThemeAttribute,
  DARK_MEDIA_QUERY,
  readStoredPreference,
  resolveTheme,
  storePreference,
  ThemeContext,
  type ThemeContextValue,
  type ThemePreference,
} from "@/lib/theme";

interface ThemeProviderProps {
  children: ReactNode;
  /** Overrides the stored preference (Storybook and tests). */
  initialPreference?: ThemePreference;
}

function subscribeToOsTheme(onChange: () => void): () => void {
  const query = window.matchMedia(DARK_MEDIA_QUERY);
  query.addEventListener("change", onChange);
  return () => {
    query.removeEventListener("change", onChange);
  };
}

function osPrefersDark(): boolean {
  return window.matchMedia(DARK_MEDIA_QUERY).matches;
}

export function ThemeProvider({ children, initialPreference }: ThemeProviderProps) {
  const [preference, setPreferenceState] = useState<ThemePreference>(
    () => initialPreference ?? readStoredPreference(window.localStorage),
  );
  const prefersDark = useSyncExternalStore(subscribeToOsTheme, osPrefersDark, () => false);

  useLayoutEffect(() => {
    applyThemeAttribute(document.documentElement, preference);
  }, [preference]);

  const setPreference = useCallback((next: ThemePreference) => {
    storePreference(window.localStorage, next);
    setPreferenceState(next);
  }, []);

  const value = useMemo<ThemeContextValue>(
    () => ({ preference, resolvedTheme: resolveTheme(preference, prefersDark), setPreference }),
    [preference, prefersDark, setPreference],
  );

  return <ThemeContext value={value}>{children}</ThemeContext>;
}
