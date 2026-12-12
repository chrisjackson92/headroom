/**
 * Hook tests (AGT-002-FE §7): success, Problem Details error, invalidation, for CON-002 §4.
 */
import { QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";

import { ApiError } from "@/lib/api/problem";
import { qk } from "@/lib/api/query-keys";
import {
  FIXTURE_ACCOUNT_ID,
  fixtureAccount,
  fixtureHistory,
  fixtureNetWorth,
} from "@/test/fixtures";
import { mockProblem, mockRoute, problem, recordRoute } from "@/test/msw-typed";
import { createTestQueryClient } from "@/test/render";
import { server } from "@/test/server";

import { useAccounts, useNetWorth, useNetWorthHistory, useUpdateAccount } from "./use-accounts";

function setup() {
  const queryClient = createTestQueryClient();
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  );
  return { queryClient, wrapper };
}

describe("useAccounts", () => {
  it("success: sends includeHidden and returns the accounts", async () => {
    let query: string | null = null;
    server.use(
      http.get("/api/accounts", ({ request }) => {
        query = new URL(request.url).search;
        return HttpResponse.json([fixtureAccount()]);
      }),
    );
    const { wrapper } = setup();
    const { result } = renderHook(() => useAccounts(true), { wrapper });
    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });
    expect(query).toBe("?includeHidden=true");
    expect(result.current.data?.[0]?.name).toBe("Plaid Checking");
  });

  it("Problem Details error: surfaces a typed ApiError", async () => {
    server.use(mockProblem("get", "/api/accounts", problem(500, "internal_error")));
    const { wrapper } = setup();
    const { result } = renderHook(() => useAccounts(), { wrapper });
    await waitFor(() => {
      expect(result.current.isError).toBe(true);
    });
    expect(result.current.error).toBeInstanceOf(ApiError);
  });
});

describe("useNetWorth and useNetWorthHistory", () => {
  it("net worth: returns the server's figures untouched", async () => {
    server.use(mockRoute("get", "/api/net-worth", 200, fixtureNetWorth()));
    const { wrapper } = setup();
    const { result } = renderHook(() => useNetWorth(), { wrapper });
    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });
    expect(result.current.data?.netWorth).toBe(31000);
  });

  it("history: always sends explicit from, to and interval", async () => {
    let search = "";
    server.use(
      http.get("/api/net-worth/history", ({ request }) => {
        search = new URL(request.url).search;
        return HttpResponse.json(fixtureHistory());
      }),
    );
    const { wrapper } = setup();
    const { result } = renderHook(
      () => useNetWorthHistory({ from: "2025-12-10", to: "2026-12-10", interval: "week" }),
      { wrapper },
    );
    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });
    expect(new URLSearchParams(search).get("from")).toBe("2025-12-10");
    expect(new URLSearchParams(search).get("to")).toBe("2026-12-10");
    expect(new URLSearchParams(search).get("interval")).toBe("week");
  });

  it("history: Problem Details error", async () => {
    server.use(mockProblem("get", "/api/net-worth/history", problem(422, "validation_failed")));
    const { wrapper } = setup();
    const { result } = renderHook(
      () => useNetWorthHistory({ from: "2020-01-01", to: "2026-12-10", interval: "day" }),
      { wrapper },
    );
    await waitFor(() => {
      expect(result.current.isError).toBe(true);
    });
    expect(result.current.error).toMatchObject({ status: 422 });
  });
});

describe("useUpdateAccount", () => {
  it("renaming is optimistic, sends the patch and refetches the money views", async () => {
    const { handler, bodies } = recordRoute(
      "patch",
      "/api/accounts/{id}",
      200,
      fixtureAccount({ name: "Rainy day" }),
    );
    server.use(handler);
    const { wrapper, queryClient } = setup();
    queryClient.setQueryData(qk.accounts.list(false), [fixtureAccount()]);
    const spy = vi.spyOn(queryClient, "invalidateQueries");
    const { result } = renderHook(() => useUpdateAccount(), { wrapper });
    act(() => {
      result.current.mutate({ id: FIXTURE_ACCOUNT_ID, patch: { name: "Rainy day" } });
    });
    await waitFor(() => {
      expect(queryClient.getQueryData<{ name: string }[]>(qk.accounts.list(false))?.[0]?.name).toBe(
        "Rainy day",
      );
    });
    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });
    expect(bodies).toEqual([{ name: "Rainy day" }]);
    const keys = spy.mock.calls.map((call) => call[0]?.queryKey);
    expect(keys).toContainEqual(qk.accounts.all);
    expect(keys).toContainEqual(qk.netWorth.all);
    expect(keys).toContainEqual(qk.dashboard.all);
  });

  it("rolls the name back when the server refuses", async () => {
    server.use(mockProblem("patch", "/api/accounts/{id}", problem(404, "not_found")));
    const { wrapper, queryClient } = setup();
    queryClient.setQueryData(qk.accounts.list(false), [fixtureAccount()]);
    const { result } = renderHook(() => useUpdateAccount(), { wrapper });
    await act(async () => {
      await expect(
        result.current.mutateAsync({ id: FIXTURE_ACCOUNT_ID, patch: { name: "Nope" } }),
      ).rejects.toMatchObject({ status: 404 });
    });
    expect(queryClient.getQueryData<{ name: string }[]>(qk.accounts.list(false))?.[0]?.name).toBe(
      "Plaid Checking",
    );
  });

  it("changing what counts toward net worth waits for the server (no optimistic figure)", async () => {
    let release: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    server.use(
      http.patch("/api/accounts/:id", async () => {
        await gate;
        return HttpResponse.json(fixtureAccount({ includeInNetWorth: false }));
      }),
    );
    const { wrapper, queryClient } = setup();
    queryClient.setQueryData(qk.accounts.list(false), [fixtureAccount()]);
    const { result } = renderHook(() => useUpdateAccount(), { wrapper });
    act(() => {
      result.current.mutate({ id: FIXTURE_ACCOUNT_ID, patch: { includeInNetWorth: false } });
    });
    await waitFor(() => {
      expect(result.current.isPending).toBe(true);
    });
    expect(
      queryClient.getQueryData<{ includeInNetWorth: boolean }[]>(qk.accounts.list(false))?.[0]
        ?.includeInNetWorth,
    ).toBe(true);
    release();
    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });
  });
});
