/**
 * Theme preference model shared by `ThemeProvider` and `useTheme` (BLU-004 §7.1).
 *
 * Design decisions:
 * - The OS preference is the default. An explicit choice sets `data-theme` on <html>, which the
 *   CSS in `styles/globals.css` treats as an override.
 * - The preference is the ONLY value Headroom keeps in localStorage (BLU-004 §4.1 step 3).
 * - Storage access is wrapped: private browsing can throw on `localStorage`, and a theme must
 *   never break the app (fail-safe: follow the OS).
 */
import { createContext } from "react";

export type ThemePreference = "system" | "light" | "dark";
export type ResolvedTheme = "light" | "dark";

export interface ThemeContextValue {
  /** What the user chose ("system" follows the OS). */
  preference: ThemePreference;
  /** The theme actually shown. */
  resolvedTheme: ResolvedTheme;
  /** Persists and applies a new preference. */
  setPreference: (preference: ThemePreference) => void;
}

export const THEME_STORAGE_KEY = "hr:theme";
export const DARK_MEDIA_QUERY = "(prefers-color-scheme: dark)";
const PREFERENCES: readonly ThemePreference[] = ["system", "light", "dark"];

export const ThemeContext = createContext<ThemeContextValue | null>(null);

function isPreference(value: unknown): value is ThemePreference {
  return typeof value === "string" && (PREFERENCES as readonly string[]).includes(value);
}

/** Reads the stored preference; anything missing or unreadable means "system". */
export function readStoredPreference(storage: Pick<Storage, "getItem">): ThemePreference {
  try {
    const stored = storage.getItem(THEME_STORAGE_KEY);
    return isPreference(stored) ? stored : "system";
  } catch {
    return "system";
  }
}

/** Persists the preference; "system" removes the key. Failures are ignored (fail-safe). */
export function storePreference(
  storage: Pick<Storage, "setItem" | "removeItem">,
  preference: ThemePreference,
): void {
  try {
    if (preference === "system") storage.removeItem(THEME_STORAGE_KEY);
    else storage.setItem(THEME_STORAGE_KEY, preference);
  } catch {
    // Storage unavailable (private mode): the choice lasts for this page view only.
  }
}

/** Sets or clears the `data-theme` override on the root element. */
export function applyThemeAttribute(root: HTMLElement, preference: ThemePreference): void {
  if (preference === "system") root.removeAttribute("data-theme");
  else root.setAttribute("data-theme", preference);
}

/** Resolves the visible theme from the preference and the OS setting. */
export function resolveTheme(preference: ThemePreference, osPrefersDark: boolean): ResolvedTheme {
  if (preference !== "system") return preference;
  return osPrefersDark ? "dark" : "light";
}
