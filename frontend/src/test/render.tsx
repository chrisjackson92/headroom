/**
 * Render helpers that mount components inside the real providers (AGT-002-FE §6 `test/`).
 *
 * - `renderWithProviders(ui)` — QueryClient (no retries, no cache sharing) + Theme + Tooltip.
 * - `renderRoute(url, { me?, routes? })` — the real `<App>` (incl. `AuthProvider`) with a memory
 *   router at `url`; the session bootstrap is mocked from `me`.
 * - `createTestQueryClient()` — a client with test-friendly defaults.
 */
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, type RenderResult } from "@testing-library/react";
import userEvent, { type UserEvent } from "@testing-library/user-event";
import type { ReactElement, ReactNode } from "react";
import { createMemoryRouter, type RouteObject } from "react-router";

import { App } from "@/app";
import { ThemeProvider } from "@/components/layout/theme-provider";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { MeDto } from "@/lib/api/types";
import { routes as appRoutes } from "@/routes/router";

import { server } from "./server";
import { fixtureMe, mockSession } from "./session";

/** Never retry, never keep data between tests. */
export function createTestQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: { retry: false, gcTime: Infinity, staleTime: 0 },
      mutations: { retry: false },
    },
  });
}

interface ProvidersProps {
  children: ReactNode;
  queryClient: QueryClient;
}

function Providers({ children, queryClient }: ProvidersProps) {
  return (
    <QueryClientProvider client={queryClient}>
      <ThemeProvider>
        <TooltipProvider>{children}</TooltipProvider>
      </ThemeProvider>
    </QueryClientProvider>
  );
}

export interface RenderWithProvidersResult extends RenderResult {
  user: UserEvent;
  queryClient: QueryClient;
}

export function renderWithProviders(
  ui: ReactElement,
  queryClient: QueryClient = createTestQueryClient(),
): RenderWithProvidersResult {
  const user = userEvent.setup();
  const result = render(ui, {
    wrapper: ({ children }) => <Providers queryClient={queryClient}>{children}</Providers>,
  });
  return { ...result, user, queryClient };
}

export interface RenderRouteResult extends RenderResult {
  user: UserEvent;
  router: ReturnType<typeof createMemoryRouter>;
  queryClient: QueryClient;
}

export interface RenderRouteOptions {
  /**
   * The session the bootstrap sees: a user (default: an ordinary signed-in user), `null` for
   * anonymous, or `"unmocked"` when the test registers `/api/auth/*` handlers itself.
   */
  me?: MeDto | null | "unmocked";
  /** Replaces the default routes. */
  routes?: RouteObject[];
}

/** Mounts the full app at `url` with a memory router. */
export function renderRoute(url: string, options: RenderRouteOptions = {}): RenderRouteResult {
  const { me = fixtureMe(), routes = appRoutes } = options;
  if (me !== "unmocked") server.use(...mockSession(me));
  const user = userEvent.setup();
  const router = createMemoryRouter(routes, { initialEntries: [url] });
  const queryClient = createTestQueryClient();
  const result = render(<App router={router} queryClient={queryClient} />);
  return { ...result, user, router, queryClient };
}
