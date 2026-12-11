/**
 * Root providers (BLU-004 §6.2): QueryClient → Theme → Tooltip → Auth → Router, plus the toaster.
 *
 * **Design decisions:**
 * - `AuthProvider` runs the csrf + me bootstrap before the router renders (BLU-004 §1.2).
 * - The router and QueryClient are injectable so tests and Storybook can mount the real tree
 *   with a memory router and a fresh cache.
 * - The toaster sits outside the router so toasts survive navigation.
 *
 * Used by: `main.tsx`; `test/render.tsx`.
 *
 * @example
 * ```tsx
 * <App router={createBrowserRouter(routes)} queryClient={createQueryClient()} />
 * ```
 */
import { type QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { RouterProvider } from "react-router";
import type { createBrowserRouter } from "react-router";

import { AuthProvider } from "@/components/layout/auth-provider";
import { ThemeProvider } from "@/components/layout/theme-provider";
import { Toaster } from "@/components/ui/sonner";
import { TooltipProvider } from "@/components/ui/tooltip";

type AppRouter = ReturnType<typeof createBrowserRouter>;

interface AppProps {
  router: AppRouter;
  queryClient: QueryClient;
}

export function App({ router, queryClient }: AppProps) {
  return (
    <QueryClientProvider client={queryClient}>
      <ThemeProvider>
        <TooltipProvider>
          <AuthProvider>
            <RouterProvider router={router} />
          </AuthProvider>
          <Toaster />
        </TooltipProvider>
      </ThemeProvider>
    </QueryClientProvider>
  );
}
