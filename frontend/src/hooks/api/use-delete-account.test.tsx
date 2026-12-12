/**
 * Hook test (AGT-002-FE §7) for `DELETE /api/me` (CON-002 §2): success, Problem Details error,
 * and that nothing is cached or invalidated (the caller ends the session).
 */
import { QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";

import { mockProblem, problem, recordRoute } from "@/test/msw-typed";
import { createTestQueryClient } from "@/test/render";
import { server } from "@/test/server";

import { useDeleteAccount } from "./use-me";

function setup() {
  const queryClient = createTestQueryClient();
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
  );
  return { queryClient, wrapper };
}

describe("useDeleteAccount", () => {
  it("success: sends the password and code, invalidates nothing", async () => {
    const del = recordRoute("delete", "/api/me", 204, null);
    server.use(del.handler);
    const { wrapper, queryClient } = setup();
    const spy = vi.spyOn(queryClient, "invalidateQueries");
    const { result } = renderHook(() => useDeleteAccount(), { wrapper });
    await act(async () => {
      await result.current.mutateAsync({ password: "pw", code: "123456" });
    });
    expect(del.bodies).toEqual([{ password: "pw", code: "123456" }]);
    expect(spy).not.toHaveBeenCalled();
  });

  it("401 invalid_credentials surfaces as a typed error", async () => {
    server.use(mockProblem("delete", "/api/me", problem(401, "invalid_credentials")));
    const { wrapper } = setup();
    const { result } = renderHook(() => useDeleteAccount(), { wrapper });
    await act(async () => {
      await expect(result.current.mutateAsync({ password: "bad" })).rejects.toMatchObject({
        status: 401,
        code: "invalid_credentials",
      });
    });
  });
});
