/**
 * Query hooks for the CON-002 §14 Health group. One file per CON-002 group (AGT-002-FE §6).
 *
 * This is also the reference implementation of the hook pattern (BLU-004 §3.3): key from
 * `qk`, `signal` passed through, `unwrap()` turns errors into `ApiError`.
 *
 * Note: `/health/*` is served outside `/api`, so the Vite dev proxy (CON-001 §1) does not
 * forward it; in production it is same-origin.
 *
 * @example
 * ```tsx
 * const ready = useHealthReady();
 * <DataBoundary query={ready} label="service status" skeleton={…}>{(s) => s}</DataBoundary>
 * ```
 */
import { useQuery } from "@tanstack/react-query";

import { api } from "@/lib/api/client";
import { unwrap } from "@/lib/api/problem";
import { qk } from "@/lib/api/query-keys";

/** `GET /health/ready`: "Healthy" when the database is reachable; 503 otherwise. */
export function useHealthReady() {
  return useQuery({
    queryKey: qk.health.ready(),
    queryFn: async ({ signal }) =>
      unwrap(await api.GET("/health/ready", { parseAs: "text", signal })),
  });
}

/** `GET /health/live`: "Healthy" when the process is up. */
export function useHealthLive() {
  return useQuery({
    queryKey: qk.health.live(),
    queryFn: async ({ signal }) =>
      unwrap(await api.GET("/health/live", { parseAs: "text", signal })),
  });
}
