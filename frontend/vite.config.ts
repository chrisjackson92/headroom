/**
 * Vite build and dev-server configuration for the Headroom SPA.
 *
 * Design decisions:
 * - Same origin only (CON-001 §1, GOV-008 A-1): the dev server proxies `/api` to the API on
 *   :5080, so the browser never makes a cross-origin call and no CORS policy is needed.
 * - The build writes to `dist/`. The container build copies it into the API's `wwwroot`
 *   (BLU-004 §2: "CI copies in Docker"), so the frontend never writes into `backend/`.
 */
import { fileURLToPath, URL } from "node:url";

import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

/** Local API origin (CON-001 §1). `HEADROOM_API_ORIGIN` lets the auth E2E suite use a different port. */
const API_ORIGIN = process.env.HEADROOM_API_ORIGIN ?? "http://localhost:5080";
/** Vite dev-server port (AGT-002-FE §1). */
const DEV_PORT = 5173;

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: { "@": fileURLToPath(new URL("./src", import.meta.url)) },
  },
  server: {
    port: DEV_PORT,
    strictPort: true,
    proxy: {
      "/api": { target: API_ORIGIN, changeOrigin: false },
    },
  },
  build: {
    outDir: "dist",
    sourcemap: true,
  },
});
