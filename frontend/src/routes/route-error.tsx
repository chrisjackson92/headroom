/**
 * Error boundary rendered in place of a route that failed to load or render (BLU-004 §8).
 *
 * **Design decisions:**
 * - Attached to EVERY route, so one broken page never blanks the shell (BLU-004 §8 "Route").
 * - 404 route responses render the not-found page.
 * - 5xx `ApiError`s show a generic message plus the `traceId`, never server `detail` (BLU-004 §8).
 * - "Reload page" is the recovery action (GOV.UK: say what happened and what to do).
 *
 * Used by: `routes/router.tsx` (`ErrorBoundary` on each route); `RootError` wraps it in a
 * `<main>` for failures above the layouts.
 *
 * @example
 * ```tsx
 * { path: "goals", lazy: …, ErrorBoundary: RouteError }
 * ```
 */
import { isRouteErrorResponse, useRouteError } from "react-router";

import { PageHeader } from "@/components/layout/page-header";
import { Button } from "@/components/ui/button";
import { ApiError } from "@/lib/api/problem";

import { NotFoundPage } from "./not-found";

const HTTP_NOT_FOUND = 404;

function traceIdOf(error: unknown): string | undefined {
  return error instanceof ApiError ? error.traceId : undefined;
}

export function RouteError() {
  const error = useRouteError();
  if (isRouteErrorResponse(error) && error.status === HTTP_NOT_FOUND) return <NotFoundPage />;
  if (error instanceof ApiError && error.status === HTTP_NOT_FOUND) return <NotFoundPage />;

  const traceId = traceIdOf(error);
  return (
    <article role="alert" data-testid="route-error">
      <PageHeader
        title="Something went wrong"
        description="This page couldn’t load. Reload the page to try again."
      />
      <Button
        onClick={() => {
          window.location.reload();
        }}
        data-testid="route-error-reload"
      >
        Reload page
      </Button>
      {traceId !== undefined && (
        <p className="mt-4 text-small text-text-secondary" data-testid="route-error-trace">
          Reference: <span className="font-mono">{traceId}</span>
        </p>
      )}
    </article>
  );
}

/** Root-level boundary: no layout is available, so it provides the `<main>` landmark itself. */
export function RootError() {
  return (
    <main id="main-content" tabIndex={-1} className="mx-auto max-w-[720px] p-4 md:p-8">
      <RouteError />
    </main>
  );
}
