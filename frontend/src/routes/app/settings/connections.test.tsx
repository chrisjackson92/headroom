import { act, screen, waitFor } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import type { PlaidLinkOptions } from "react-plaid-link";
import { toast } from "sonner";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { IMPORT_MAX_MS, IMPORT_POLL_MS } from "@/hooks/use-import-watch";
import { FIXTURE_CONNECTION_ID, fixtureConnection } from "@/test/fixtures";
import { mockProblem, mockRoute, problem } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

const plaid = vi.hoisted(() => ({ options: null as PlaidLinkOptions | null, open: vi.fn() }));
vi.mock("react-plaid-link", () => ({
  usePlaidLink: (options: PlaidLinkOptions) => {
    plaid.options = options;
    return { open: plaid.open, ready: true, error: null, exit: vi.fn(), submit: vi.fn() };
  },
}));

const LINK_OK = { linkToken: "link-sandbox-1", expiration: "2026-12-10T16:00:00Z" } as const;
const URL_CONNECTIONS = "/settings/connections";
const SLOW_FIRST_LOAD_MS = 4000;

beforeEach(() => {
  plaid.options = null;
  plaid.open.mockClear();
});

afterEach(() => {
  vi.useRealTimers();
  vi.restoreAllMocks();
});

describe("Settings › Linked accounts: four data states (BLU-004 §5.1)", () => {
  it("loading: a busy region, then the list", async () => {
    server.use(mockRoute("get", "/api/connections", 200, [fixtureConnection()]));
    renderRoute(URL_CONNECTIONS);
    // The first test pays for the lazy route chunk, which can be slow when files run in parallel.
    expect(
      await screen.findByTestId("connections-loading", {}, { timeout: SLOW_FIRST_LOAD_MS }),
    ).toHaveAttribute("aria-busy", "true");
    expect(await screen.findByTestId("connections-content")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "First Platypus Bank" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 1, name: "Linked accounts" })).toBeInTheDocument();
  });

  it("empty: explains and points to linking", async () => {
    server.use(mockRoute("get", "/api/connections", 200, []));
    renderRoute(URL_CONNECTIONS);
    expect(await screen.findByText("No linked accounts yet")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Link a sandbox account" })).toBeInTheDocument();
  });

  it("error: says what happened and retries", async () => {
    server.use(mockProblem("get", "/api/connections", problem(502, "provider_unavailable")));
    const { user } = renderRoute(URL_CONNECTIONS);
    expect(await screen.findByTestId("connections-error")).toHaveTextContent(
      "temporarily unavailable",
    );
    server.use(mockRoute("get", "/api/connections", 200, [fixtureConnection()]));
    await user.click(screen.getByRole("button", { name: "Try again" }));
    expect(await screen.findByTestId("connections-content")).toBeInTheDocument();
  });
});

describe("real linking is gated by the user's flags (BLU-004 §4.3, CON-002 §1)", () => {
  beforeEach(() => {
    server.use(mockRoute("get", "/api/connections", 200, []));
  });

  it("no MFA: explains and links to Security settings, no real-link button", async () => {
    renderRoute(URL_CONNECTIONS, {
      me: fixtureMe({ mfaEnabled: false, realLinkingEnabled: true }),
    });
    const explainer = await screen.findByTestId("real-linking-explainer");
    expect(explainer).toHaveTextContent("turn on two-step verification");
    expect(screen.getByRole("link", { name: "Open Security settings" })).toHaveAttribute(
      "href",
      "/settings/security",
    );
    expect(screen.queryByRole("button", { name: "Link a real account" })).not.toBeInTheDocument();
  });

  it("MFA but not allowlisted: says real linking is not on yet", async () => {
    renderRoute(URL_CONNECTIONS, {
      me: fixtureMe({ mfaEnabled: true, realLinkingEnabled: false }),
    });
    expect(await screen.findByTestId("real-linking-explainer")).toHaveTextContent(
      "isn’t turned on for your account yet",
    );
    expect(screen.queryByRole("button", { name: "Link a real account" })).not.toBeInTheDocument();
  });

  it("MFA and allowlisted: offers real linking in production", async () => {
    let environment: unknown = null;
    server.use(
      http.post("/api/connections/link-token", async ({ request }) => {
        environment = ((await request.json()) as { environment: string }).environment;
        return HttpResponse.json(LINK_OK);
      }),
    );
    const { user } = renderRoute(URL_CONNECTIONS, {
      me: fixtureMe({ mfaEnabled: true, realLinkingEnabled: true }),
    });
    await user.click(await screen.findByRole("button", { name: "Link a real account" }));
    await waitFor(() => {
      expect(environment).toBe("production");
    });
  });

  it("the sandbox hint shows the test credentials", async () => {
    renderRoute(URL_CONNECTIONS);
    expect(await screen.findByTestId("sandbox-linking")).toHaveTextContent("user_good");
    expect(screen.getByTestId("sandbox-linking")).toHaveTextContent("pass_good");
  });
});

describe("reconnect from the top bar (T-045)", () => {
  it("?reconnect=<id> opens update mode for that connection, then drops the parameter", async () => {
    const bodies: unknown[] = [];
    server.use(
      mockRoute("get", "/api/connections", 200, [
        fixtureConnection({ status: "reauthRequired", statusMessage: "Sign in again." }),
      ]),
      http.post("/api/connections/link-token", async ({ request }) => {
        bodies.push(await request.json());
        return HttpResponse.json(LINK_OK);
      }),
    );
    const { router } = renderRoute(`${URL_CONNECTIONS}?reconnect=${FIXTURE_CONNECTION_ID}`);
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalledTimes(1);
    });
    expect(bodies).toEqual([
      { provider: "plaid", environment: "sandbox", connectionId: FIXTURE_CONNECTION_ID },
    ]);
    await waitFor(() => {
      expect(router.state.location.search).toBe("");
    });
    expect(plaid.open).toHaveBeenCalledTimes(1);
  });
});

describe("importing after Link (BLU-004 §4.3)", () => {
  async function linkOnce() {
    const success = vi.spyOn(toast, "success").mockReturnValue(1);
    let polls = 0;
    server.use(
      mockRoute("post", "/api/connections/link-token", 200, LINK_OK),
      http.post("/api/connections/exchange", () =>
        HttpResponse.json(fixtureConnection({ lastSyncedAt: null }), { status: 201 }),
      ),
      http.get("/api/connections", () => {
        polls += 1;
        // The first two answers have no sync yet; the third has the first import.
        const synced = polls >= 3 ? "2026-12-10T15:04:05Z" : null;
        return HttpResponse.json([fixtureConnection({ lastSyncedAt: synced })]);
      }),
    );
    vi.useFakeTimers({ shouldAdvanceTime: true });
    const { user } = renderRoute(URL_CONNECTIONS);
    await user.click(await screen.findByRole("button", { name: "Link a sandbox account" }));
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalled();
    });
    const onSuccess = plaid.options?.onSuccess as (t: string, m: unknown) => void;
    act(() => {
      onSuccess("public-sandbox-1", {
        institution: { name: "First Platypus Bank", institution_id: "ins_1" },
      });
    });
    return { success, polls: () => polls };
  }

  it("says it is importing, polls every 5 s, and stops when the first sync lands", async () => {
    const { success, polls } = await linkOnce();
    expect(await screen.findByTestId("import-status")).toHaveTextContent("Importing transactions…");
    for (let i = 0; i < 4 && polls() < 3; i += 1) {
      await act(async () => {
        await vi.advanceTimersByTimeAsync(IMPORT_POLL_MS);
      });
    }
    await waitFor(() => {
      expect(success).toHaveBeenCalledWith("First Platypus Bank is up to date.");
    });
    expect(screen.getByTestId("import-status")).toHaveTextContent("");
    const settled = polls();
    await act(async () => {
      await vi.advanceTimersByTimeAsync(IMPORT_POLL_MS * 3);
    });
    expect(polls()).toBe(settled);
  });

  it("gives up after 2 minutes with a calm message", async () => {
    server.use(
      mockRoute("post", "/api/connections/link-token", 200, LINK_OK),
      mockRoute(
        "post",
        "/api/connections/exchange",
        201,
        fixtureConnection({ lastSyncedAt: null }),
      ),
      mockRoute("get", "/api/connections", 200, [fixtureConnection({ lastSyncedAt: null })]),
    );
    vi.useFakeTimers({ shouldAdvanceTime: true });
    const { user } = renderRoute(URL_CONNECTIONS);
    await user.click(await screen.findByRole("button", { name: "Link a sandbox account" }));
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalled();
    });
    act(() => {
      (plaid.options?.onSuccess as (t: string, m: unknown) => void)("p", {
        institution: { name: "First Platypus Bank", institution_id: "ins_1" },
      });
    });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(IMPORT_MAX_MS + IMPORT_POLL_MS);
    });
    expect(await screen.findByTestId("import-status")).toHaveTextContent("Still importing");
  });
});
