import { act, render, renderHook, screen } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";

import { useTheme } from "@/hooks/use-theme";
import { THEME_STORAGE_KEY, readStoredPreference, storePreference } from "@/lib/theme";

import { ThemeProvider } from "./theme-provider";

function wrapper({ children }: { children: ReactNode }) {
  return <ThemeProvider>{children}</ThemeProvider>;
}

describe("ThemeProvider", () => {
  it("follows the OS by default: no data-theme override", () => {
    const { result } = renderHook(() => useTheme(), { wrapper });
    expect(result.current.preference).toBe("system");
    expect(result.current.resolvedTheme).toBe("light");
    expect(document.documentElement).not.toHaveAttribute("data-theme");
  });

  it("resolves to dark when the OS prefers dark", () => {
    vi.spyOn(window, "matchMedia").mockImplementation(
      (query) =>
        ({
          matches: true,
          media: query,
          addEventListener: vi.fn(),
          removeEventListener: vi.fn(),
        }) as unknown as MediaQueryList,
    );
    const { result } = renderHook(() => useTheme(), { wrapper });
    expect(result.current.resolvedTheme).toBe("dark");
  });

  it("an explicit choice sets data-theme and persists only the preference", () => {
    const { result } = renderHook(() => useTheme(), { wrapper });
    act(() => {
      result.current.setPreference("dark");
    });
    expect(document.documentElement).toHaveAttribute("data-theme", "dark");
    expect(result.current.resolvedTheme).toBe("dark");
    expect(window.localStorage.getItem(THEME_STORAGE_KEY)).toBe("dark");

    act(() => {
      result.current.setPreference("system");
    });
    expect(document.documentElement).not.toHaveAttribute("data-theme");
    expect(window.localStorage.getItem(THEME_STORAGE_KEY)).toBeNull();
  });

  it("restores a stored preference", () => {
    window.localStorage.setItem(THEME_STORAGE_KEY, "light");
    render(
      <ThemeProvider>
        <p>content</p>
      </ThemeProvider>,
    );
    expect(screen.getByText("content")).toBeInTheDocument();
    expect(document.documentElement).toHaveAttribute("data-theme", "light");
  });

  it("useTheme outside the provider is a wiring error", () => {
    vi.spyOn(console, "error").mockImplementation(() => undefined);
    expect(() => renderHook(() => useTheme())).toThrow(/inside <ThemeProvider>/);
  });
});

describe("theme storage is fail-safe", () => {
  it("ignores unknown values and storage errors", () => {
    expect(readStoredPreference({ getItem: () => "purple" })).toBe("system");
    expect(
      readStoredPreference({
        getItem: () => {
          throw new Error("denied");
        },
      }),
    ).toBe("system");
    expect(() => {
      storePreference(
        {
          setItem: () => {
            throw new Error("denied");
          },
          removeItem: () => undefined,
        },
        "dark",
      );
    }).not.toThrow();
  });
});
