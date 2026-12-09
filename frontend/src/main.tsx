/**
 * SPA entry point: mounts the React tree into `#root`.
 *
 * Providers (QueryClient, Theme, Router, Toaster) are composed in `app.tsx` (BLU-004 §6.2).
 */
import "./styles/globals.css";

import { StrictMode } from "react";
import { createRoot } from "react-dom/client";

import { ThemeProvider } from "./components/layout/theme-provider";

const rootElement = document.getElementById("root");
if (rootElement === null) {
  throw new Error("index.html is missing the #root element.");
}

createRoot(rootElement).render(
  <StrictMode>
    <ThemeProvider>
      <main>
        <h1 className="text-heading-xl">Headroom</h1>
      </main>
    </ThemeProvider>
  </StrictMode>,
);
