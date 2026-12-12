/**
 * Global setup for the `unit` Vitest project (jsdom).
 *
 * - Registers jest-dom matchers.
 * - Starts the MSW server; unhandled requests fail the test so every call is mocked on purpose.
 * - Polyfills browser APIs jsdom lacks (`matchMedia`, `ResizeObserver`, `scrollIntoView`).
 */
import "@testing-library/jest-dom/vitest";

import { cleanup, configure } from "@testing-library/react";
import { afterAll, afterEach } from "vitest";

import { server } from "./server";

function installMatchMedia(): void {
  if (typeof window.matchMedia === "function") return;
  // Only the modern listener API is provided; the app never uses addListener/removeListener.
  window.matchMedia = (query: string): MediaQueryList =>
    ({
      matches: false,
      media: query,
      onchange: null,
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
      dispatchEvent: () => false,
    }) as unknown as MediaQueryList;
}

class ResizeObserverStub implements ResizeObserver {
  observe(): void {
    /* jsdom has no layout; nothing to observe. */
  }
  unobserve(): void {
    /* no-op */
  }
  disconnect(): void {
    /* no-op */
  }
}

// Lazy route chunks (Recharts, forms) transform on first use; under a parallel run that can
// exceed the 1 s default, which made unrelated tests flaky. Waits still return as soon as true.
configure({ asyncUtilTimeout: 4000 });
installMatchMedia();
globalThis.ResizeObserver = ResizeObserverStub;
Element.prototype.scrollIntoView = function scrollIntoView() {
  /* jsdom has no layout; scrolling is a no-op. */
};

// Listen at module load, not in beforeAll: openapi-fetch captures `globalThis.fetch` when the
// client module is imported, which happens before any beforeAll hook runs.
server.listen({ onUnhandledFrame: "error" });

afterEach(() => {
  cleanup();
  server.resetHandlers();
  window.localStorage.clear();
  document.documentElement.removeAttribute("data-theme");
  document.cookie.split(";").forEach((cookie) => {
    const name = cookie.split("=")[0]?.trim();
    if (name) document.cookie = `${name}=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/`;
  });
});

afterAll(() => {
  server.close();
});
