/**
 * SPA entry point: creates the browser router and QueryClient and mounts `<App>` into `#root`.
 *
 * Providers are composed in `app.tsx`; routes in `routes/router.tsx` (BLU-004 §6).
 */
import "./styles/globals.css";

import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter } from "react-router";

import { App } from "./app";
import { createQueryClient } from "./lib/api/query-client";
import { routes } from "./routes/router";

const rootElement = document.getElementById("root");
if (rootElement === null) {
  throw new Error("index.html is missing the #root element.");
}

createRoot(rootElement).render(
  <StrictMode>
    <App router={createBrowserRouter(routes)} queryClient={createQueryClient()} />
  </StrictMode>,
);
