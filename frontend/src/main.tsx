/**
 * SPA entry point: mounts the React tree into `#root`.
 *
 * Providers (QueryClient, Theme, Router, Toaster) are composed in `app.tsx` (BLU-004 §6.2).
 */
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";

const rootElement = document.getElementById("root");
if (rootElement === null) {
  throw new Error("index.html is missing the #root element.");
}

createRoot(rootElement).render(
  <StrictMode>
    <main>
      <h1>Headroom</h1>
    </main>
  </StrictMode>,
);
