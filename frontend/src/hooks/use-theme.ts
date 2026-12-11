/**
 * Reads the current theme and the setter from `ThemeProvider`.
 *
 * @throws Error when used outside `ThemeProvider` (a wiring bug, not a runtime condition).
 *
 * @example
 * ```tsx
 * const { resolvedTheme, setPreference } = useTheme();
 * ```
 */
import { use } from "react";

import { ThemeContext, type ThemeContextValue } from "@/lib/theme";

export function useTheme(): ThemeContextValue {
  const value = use(ThemeContext);
  if (value === null) {
    throw new Error("useTheme must be used inside <ThemeProvider>.");
  }
  return value;
}
