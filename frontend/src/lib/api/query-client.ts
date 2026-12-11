/**
 * TanStack Query client with the BLU-004 §3.3 defaults.
 *
 * - `staleTime` 30 s.
 * - `retry` once, never on 4xx (`ApiError.isClientError`): the same request would fail again.
 * - `refetchOnWindowFocus` off by default; dashboard and budget queries opt in per query.
 * - Mutations never retry (they are not idempotent in general).
 *
 * @example
 * ```tsx
 * const client = createQueryClient();
 * <QueryClientProvider client={client}>…</QueryClientProvider>
 * ```
 */
import { QueryClient } from "@tanstack/react-query";

import { ApiError } from "./problem";

export const STALE_TIME_MS = 30_000;
export const MAX_QUERY_RETRIES = 1;

/** Retry policy: at most once, and never for client errors. */
export function shouldRetry(failureCount: number, error: unknown): boolean {
  if (error instanceof ApiError && error.isClientError) return false;
  return failureCount < MAX_QUERY_RETRIES;
}

export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: STALE_TIME_MS,
        retry: shouldRetry,
        refetchOnWindowFocus: false,
      },
      mutations: { retry: false },
    },
  });
}
