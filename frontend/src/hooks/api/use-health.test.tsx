/**
 * Reference hook tests (AGT-002-FE §7): success, Problem Details error, invalidation — through
 * the real client and MSW handlers typed from schema.d.ts. The last block is the reference
 * integration test for a data region (BLU-004 §5.1) built on `DataBoundary`.
 */
import { QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, screen, waitFor } from "@testing-library/react";
import { delay } from "msw";
import { http, HttpResponse } from "msw/http";
import type { ReactNode } from "react";
import { describe, expect, it } from "vitest";

import { DataBoundary } from "@/components/domain/data-boundary";
import { ApiError } from "@/lib/api/problem";
import { qk } from "@/lib/api/query-keys";
import { mockProblem, mockRoute, problem } from "@/test/msw-typed";
import { createTestQueryClient, renderWithProviders } from "@/test/render";
import { server } from "@/test/server";

import { useHealthLive, useHealthReady } from "./use-health";

function setup() {
  const queryClient = createTestQueryClient();
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  );
  return { queryClient, wrapper };
}

describe("useHealthReady (CON-002 §14)", () => {
  it("success: returns the body", async () => {
    server.use(mockRoute("get", "/health/ready", 200, "Healthy"));
    const { wrapper } = setup();
    const { result } = renderHook(() => useHealthReady(), { wrapper });
    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });
    expect(result.current.data).toBe("Healthy");
  });

  it("Problem Details error: surfaces a typed ApiError", async () => {
    server.use(mockProblem("get", "/health/ready", problem(500, "internal_error")));
    const { wrapper } = setup();
    const { result } = renderHook(() => useHealthReady(), { wrapper });
    await waitFor(() => {
      expect(result.current.isError).toBe(true);
    });
    expect(result.current.error).toBeInstanceOf(ApiError);
    expect(result.current.error).toMatchObject({ status: 500, code: "internal_error" });
  });

  it("invalidating qk.health.all refetches", async () => {
    server.use(mockRoute("get", "/health/ready", 200, "Healthy"));
    const { wrapper, queryClient } = setup();
    const { result } = renderHook(() => useHealthReady(), { wrapper });
    await waitFor(() => {
      expect(result.current.data).toBe("Healthy");
    });

    server.use(mockRoute("get", "/health/ready", 503, "Unhealthy"));
    await act(async () => {
      await queryClient.invalidateQueries({ queryKey: qk.health.all });
    });
    // Read the cache: the hook result only re-renders for properties it already tracked.
    await waitFor(() => {
      expect(queryClient.getQueryState(qk.health.ready())?.error).toMatchObject({ status: 503 });
    });
  });

  it("useHealthLive uses its own key", async () => {
    server.use(mockRoute("get", "/health/live", 200, "Healthy"));
    const { wrapper, queryClient } = setup();
    const { result } = renderHook(() => useHealthLive(), { wrapper });
    await waitFor(() => {
      expect(result.current.data).toBe("Healthy");
    });
    expect(queryClient.getQueryData(qk.health.live())).toBe("Healthy");
  });
});

function ServiceStatus() {
  const ready = useHealthReady();
  return (
    <DataBoundary
      query={ready}
      label="service status"
      skeleton={<p>…</p>}
      skeletonDelayMs={0}
      data-testid="status"
    >
      {(status) => <p>Service: {status}</p>}
    </DataBoundary>
  );
}

describe("data region integration: DataBoundary + hook + MSW (BLU-004 §5.1)", () => {
  it("loading, then content", async () => {
    server.use(
      http.get("/health/ready", async () => {
        await delay(50);
        return HttpResponse.text("Healthy");
      }),
    );
    renderWithProviders(<ServiceStatus />);
    expect(screen.getByTestId("status-loading")).toHaveAttribute("aria-busy", "true");
    expect(await screen.findByText("Service: Healthy")).toBeInTheDocument();
  });

  it("error, then Try again recovers", async () => {
    server.use(mockProblem("get", "/health/ready", problem(500, "internal_error")));
    const { user } = renderWithProviders(<ServiceStatus />);
    expect(await screen.findByRole("alert")).toBeInTheDocument();

    server.use(mockRoute("get", "/health/ready", 200, "Healthy"));
    await user.click(screen.getByRole("button", { name: "Try again" }));
    expect(await screen.findByText("Service: Healthy")).toBeInTheDocument();
  });
});
