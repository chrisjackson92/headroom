/**
 * Hook tests (AGT-002-FE §7): success, Problem Details error, invalidation, for CON-002 §3.
 */
import { type QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import type { ReactNode } from "react";
import { describe, expect, it, type MockInstance, vi } from "vitest";

import { ApiError } from "@/lib/api/problem";
import { qk } from "@/lib/api/query-keys";
import { FIXTURE_CONNECTION_ID, fixtureConnection } from "@/test/fixtures";
import { mockProblem, mockRoute, problem, recordRoute } from "@/test/msw-typed";
import { createTestQueryClient } from "@/test/render";
import { server } from "@/test/server";

import {
  useConnections,
  useDisconnect,
  useExchangeConnection,
  useLinkToken,
  useReconnected,
  useSyncConnection,
} from "./use-connections";

function setup() {
  const queryClient = createTestQueryClient();
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  );
  return { queryClient, wrapper };
}

const MONEY_VIEWS = [qk.connections.all, qk.accounts.all, qk.netWorth.all, qk.dashboard.all];

function expectMoneyViewsInvalidated(spy: MockInstance<QueryClient["invalidateQueries"]>) {
  const keys = spy.mock.calls.map((call) => call[0]?.queryKey);
  for (const key of MONEY_VIEWS) expect(keys).toContainEqual(key);
}

describe("useConnections", () => {
  it("success: returns the connections", async () => {
    server.use(mockRoute("get", "/api/connections", 200, [fixtureConnection()]));
    const { wrapper } = setup();
    const { result } = renderHook(() => useConnections(), { wrapper });
    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });
    expect(result.current.data?.[0]?.institutionName).toBe("First Platypus Bank");
  });

  it("Problem Details error: surfaces a typed ApiError", async () => {
    server.use(mockProblem("get", "/api/connections", problem(502, "provider_unavailable")));
    const { wrapper } = setup();
    const { result } = renderHook(() => useConnections(), { wrapper });
    await waitFor(() => {
      expect(result.current.isError).toBe(true);
    });
    expect(result.current.error).toBeInstanceOf(ApiError);
    expect(result.current.error).toMatchObject({ status: 502, code: "provider_unavailable" });
  });
});

describe("useLinkToken", () => {
  it("sends the provider, environment and, in update mode, the connection id", async () => {
    const { handler, bodies } = recordRoute("post", "/api/connections/link-token", 200, {
      linkToken: "link-sandbox-token",
      expiration: "2026-12-10T16:00:00Z",
    });
    server.use(handler);
    const { wrapper } = setup();
    const { result } = renderHook(() => useLinkToken(), { wrapper });
    await act(async () => {
      await result.current.mutateAsync({ environment: "sandbox" });
      await result.current.mutateAsync({
        environment: "production",
        connectionId: FIXTURE_CONNECTION_ID,
      });
    });
    expect(bodies).toEqual([
      { provider: "plaid", environment: "sandbox" },
      { provider: "plaid", environment: "production", connectionId: FIXTURE_CONNECTION_ID },
    ]);
  });

  it.each([["real_linking_disabled"], ["mfa_required_for_action"]])(
    "403 %s surfaces as a typed error",
    async (code) => {
      server.use(mockProblem("post", "/api/connections/link-token", problem(403, code)));
      const { wrapper } = setup();
      const { result } = renderHook(() => useLinkToken(), { wrapper });
      await act(async () => {
        await expect(
          result.current.mutateAsync({ environment: "production" }),
        ).rejects.toMatchObject({
          status: 403,
          code,
        });
      });
    },
  );
});

describe("useExchangeConnection", () => {
  it("sends the Idempotency-Key header and refetches the money views", async () => {
    let key: string | null = null;
    server.use(
      http.post("/api/connections/exchange", ({ request }) => {
        key = request.headers.get("Idempotency-Key");
        return HttpResponse.json(fixtureConnection(), { status: 201 });
      }),
    );
    const { wrapper, queryClient } = setup();
    const spy = vi.spyOn(queryClient, "invalidateQueries");
    const { result } = renderHook(() => useExchangeConnection(), { wrapper });
    await act(async () => {
      await result.current.mutateAsync({
        environment: "sandbox",
        publicToken: "public-sandbox-token",
        institutionId: "ins_1",
        institutionName: "First Platypus Bank",
        idempotencyKey: "11111111-1111-4111-8111-111111111111",
      });
    });
    expect(key).toBe("11111111-1111-4111-8111-111111111111");
    expectMoneyViewsInvalidated(spy);
  });

  it("409 duplicate_connection surfaces as a typed error", async () => {
    server.use(
      mockProblem("post", "/api/connections/exchange", problem(409, "duplicate_connection")),
    );
    const { wrapper } = setup();
    const { result } = renderHook(() => useExchangeConnection(), { wrapper });
    await act(async () => {
      await expect(
        result.current.mutateAsync({
          environment: "sandbox",
          publicToken: "p",
          institutionId: "ins_1",
          institutionName: "Bank",
          idempotencyKey: "k",
        }),
      ).rejects.toMatchObject({ status: 409, code: "duplicate_connection" });
    });
  });

  it("does not keep the public token in the mutation cache after it settles", async () => {
    server.use(mockRoute("post", "/api/connections/exchange", 201, fixtureConnection()));
    const { wrapper, queryClient } = setup();
    const { result, unmount } = renderHook(() => useExchangeConnection(), { wrapper });
    await act(async () => {
      await result.current.mutateAsync({
        environment: "sandbox",
        publicToken: "public-sandbox-token",
        institutionId: "ins_1",
        institutionName: "Bank",
        idempotencyKey: "k",
      });
    });
    unmount();
    await waitFor(() => {
      expect(queryClient.getMutationCache().getAll()).toHaveLength(0);
    });
  });
});

describe("sync, reconnected and disconnect", () => {
  it("sync: 202 then refetches connections; 429 carries Retry-After", async () => {
    server.use(mockRoute("post", "/api/connections/{id}/sync", 202, { message: "Sync started." }));
    const { wrapper, queryClient } = setup();
    const spy = vi.spyOn(queryClient, "invalidateQueries");
    const { result } = renderHook(() => useSyncConnection(), { wrapper });
    await act(async () => {
      await result.current.mutateAsync(FIXTURE_CONNECTION_ID);
    });
    expect(spy.mock.calls.map((c) => c[0]?.queryKey)).toContainEqual(qk.connections.all);

    server.use(
      mockProblem("post", "/api/connections/{id}/sync", problem(429, "rate_limited"), {
        "Retry-After": "1800",
      }),
    );
    await act(async () => {
      await expect(result.current.mutateAsync(FIXTURE_CONNECTION_ID)).rejects.toMatchObject({
        status: 429,
        retryAfterSeconds: 1800,
      });
    });
  });

  it("reconnected: 204 and refetch of the money views", async () => {
    server.use(mockRoute("post", "/api/connections/{id}/reconnected", 204, null));
    const { wrapper, queryClient } = setup();
    const spy = vi.spyOn(queryClient, "invalidateQueries");
    const { result } = renderHook(() => useReconnected(), { wrapper });
    await act(async () => {
      await result.current.mutateAsync(FIXTURE_CONNECTION_ID);
    });
    expectMoneyViewsInvalidated(spy);
  });

  it("disconnect: sends the chosen mode and refetches the money views", async () => {
    const modes: (string | null)[] = [];
    server.use(
      http.delete("/api/connections/:id", ({ request }) => {
        modes.push(new URL(request.url).searchParams.get("mode"));
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { wrapper, queryClient } = setup();
    const spy = vi.spyOn(queryClient, "invalidateQueries");
    const { result } = renderHook(() => useDisconnect(), { wrapper });
    await act(async () => {
      await result.current.mutateAsync({ id: FIXTURE_CONNECTION_ID, mode: "keepHistory" });
      await result.current.mutateAsync({ id: FIXTURE_CONNECTION_ID, mode: "deleteData" });
    });
    expect(modes).toEqual(["keepHistory", "deleteData"]);
    expectMoneyViewsInvalidated(spy);
  });
});
