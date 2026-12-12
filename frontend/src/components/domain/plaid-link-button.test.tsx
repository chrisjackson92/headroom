import { screen, waitFor } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import type { PlaidLinkOptions } from "react-plaid-link";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { FIXTURE_CONNECTION_ID, fixtureConnection } from "@/test/fixtures";
import { mockProblem, mockRoute, problem } from "@/test/msw-typed";
import { renderWithProviders } from "@/test/render";
import { server } from "@/test/server";

import { PlaidLinkButton } from "./plaid-link-button";

/** The fake stands in for the Plaid script: mounting it is the moment the script would load. */
const plaid = vi.hoisted(() => ({
  mounts: 0,
  options: null as PlaidLinkOptions | null,
  open: vi.fn(),
}));

vi.mock("react-plaid-link", () => ({
  usePlaidLink: (options: PlaidLinkOptions) => {
    plaid.mounts += 1;
    plaid.options = options;
    return { open: plaid.open, ready: true, error: null, exit: vi.fn(), submit: vi.fn() };
  },
}));

const LINK_TOKEN = "link-sandbox-0a1b2c3d";
const PUBLIC_TOKEN = "public-sandbox-9z8y7x";
const LINK_OK = { linkToken: LINK_TOKEN, expiration: "2026-12-10T16:00:00Z" } as const;
const METADATA = {
  institution: { name: "First Platypus Bank", institution_id: "ins_109508" },
  accounts: [],
  link_session_id: "s",
};

function renderButton(props: Partial<React.ComponentProps<typeof PlaidLinkButton>> = {}) {
  return renderWithProviders(
    <MemoryRouter>
      <PlaidLinkButton environment="sandbox" {...props}>
        Link an account
      </PlaidLinkButton>
    </MemoryRouter>,
  );
}

/** Everything a Storage holds, as one string, to search for secrets. */
function storageDump(storage: Storage): string {
  const entries: string[] = [];
  for (let i = 0; i < storage.length; i += 1) {
    const key = storage.key(i);
    if (key !== null) entries.push(`${key}=${storage.getItem(key) ?? ""}`);
  }
  return entries.join("\n");
}

function succeed(): void {
  const onSuccess = plaid.options?.onSuccess as (t: string, m: unknown) => void;
  onSuccess(PUBLIC_TOKEN, METADATA);
}

beforeEach(() => {
  plaid.mounts = 0;
  plaid.options = null;
  plaid.open.mockClear();
});

describe("PlaidLinkButton: link mode (BLU-004 §4.3)", () => {
  it("does not load Plaid until the user starts linking", () => {
    renderButton();
    expect(plaid.mounts).toBe(0);
  });

  it("fetches a link token, opens Link, then exchanges with one Idempotency-Key", async () => {
    const exchanged: { key: string | null; body: unknown }[] = [];
    server.use(
      mockRoute("post", "/api/connections/link-token", 200, LINK_OK),
      http.post("/api/connections/exchange", async ({ request }) => {
        exchanged.push({
          key: request.headers.get("Idempotency-Key"),
          body: await request.json(),
        });
        return HttpResponse.json(fixtureConnection(), { status: 201 });
      }),
    );
    const onLinked = vi.fn();
    const { user } = renderButton({ onLinked });
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalled();
    });
    expect(plaid.options?.token).toBe(LINK_TOKEN);

    succeed();
    await waitFor(() => {
      expect(onLinked).toHaveBeenCalledWith({
        mode: "linked",
        connectionId: FIXTURE_CONNECTION_ID,
        institutionName: "First Platypus Bank",
      });
    });
    expect(exchanged[0]?.key).toMatch(/^[0-9a-f-]{36}$/);
    expect(exchanged[0]?.body).toEqual({
      provider: "plaid",
      environment: "sandbox",
      publicToken: PUBLIC_TOKEN,
      institutionId: "ins_109508",
      institutionName: "First Platypus Bank",
    });
  });

  it("a new Link session uses a new Idempotency-Key", async () => {
    const keys: (string | null)[] = [];
    server.use(
      mockRoute("post", "/api/connections/link-token", 200, LINK_OK),
      http.post("/api/connections/exchange", ({ request }) => {
        keys.push(request.headers.get("Idempotency-Key"));
        return HttpResponse.json(fixtureConnection(), { status: 201 });
      }),
    );
    const { user } = renderButton();
    for (let session = 0; session < 2; session += 1) {
      await user.click(screen.getByRole("button", { name: "Link an account" }));
      await waitFor(() => {
        expect(plaid.options?.token).toBe(LINK_TOKEN);
      });
      succeed();
      await waitFor(() => {
        expect(keys).toHaveLength(session + 1);
      });
      await waitFor(() => {
        expect(screen.getByRole("button", { name: "Link an account" })).toBeEnabled();
      });
    }
    expect(keys[0]).not.toBe(keys[1]);
  });

  it("never puts either token in storage, the page text or the console", async () => {
    const log = vi.spyOn(console, "log");
    const error = vi.spyOn(console, "error");
    server.use(
      mockRoute("post", "/api/connections/link-token", 200, LINK_OK),
      mockRoute("post", "/api/connections/exchange", 201, fixtureConnection()),
    );
    const { user } = renderButton();
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalled();
    });
    succeed();
    await waitFor(() => {
      expect(screen.getByRole("button", { name: "Link an account" })).toBeEnabled();
    });
    expect(storageDump(window.localStorage)).not.toMatch(/link-sandbox|public-sandbox/);
    expect(storageDump(window.sessionStorage)).not.toMatch(/link-sandbox|public-sandbox/);
    expect(document.body.textContent).not.toMatch(/link-sandbox|public-sandbox/);
    expect(window.location.href).not.toMatch(/link-sandbox|public-sandbox/);
    expect(log).not.toHaveBeenCalled();
    expect(error).not.toHaveBeenCalled();
  });

  it("409 duplicate_connection names the institution", async () => {
    server.use(
      mockRoute("post", "/api/connections/link-token", 200, LINK_OK),
      mockProblem("post", "/api/connections/exchange", problem(409, "duplicate_connection")),
    );
    const { user } = renderButton();
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalled();
    });
    succeed();
    expect(await screen.findByRole("alert")).toHaveTextContent(
      "You’ve already linked First Platypus Bank.",
    );
  });

  it("a Link exit with an error is a recoverable message; a plain exit is silent", async () => {
    server.use(mockRoute("post", "/api/connections/link-token", 200, LINK_OK));
    const { user } = renderButton();
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalled();
    });
    const onExit = plaid.options?.onExit as (e: unknown, m: unknown) => void;
    onExit(null, {});
    await waitFor(() => {
      expect(screen.getByRole("button", { name: "Link an account" })).toBeEnabled();
    });
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Link an account" }));
    await waitFor(() => {
      expect(plaid.options?.token).toBe(LINK_TOKEN);
    });
    (plaid.options?.onExit as (e: unknown, m: unknown) => void)(
      { error_code: "INTERNAL_SERVER_ERROR", error_type: "API_ERROR" },
      {},
    );
    expect(await screen.findByRole("alert")).toHaveTextContent(/Nothing was changed.*try again/);
    expect(screen.getByRole("button", { name: "Link an account" })).toBeEnabled();
  });

  it("success without an institution or token is a recoverable failure", async () => {
    server.use(mockRoute("post", "/api/connections/link-token", 200, LINK_OK));
    const { user } = renderButton();
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalled();
    });
    (plaid.options?.onSuccess as (t: null, m: unknown) => void)(null, { institution: null });
    expect(await screen.findByRole("alert")).toHaveTextContent("Nothing was changed");
  });
});

describe("PlaidLinkButton: errors from the server (CON-002 §3)", () => {
  it("403 real_linking_disabled explains that real linking is off", async () => {
    server.use(
      mockProblem("post", "/api/connections/link-token", problem(403, "real_linking_disabled")),
    );
    const { user } = renderButton({ environment: "production" });
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("isn’t turned on");
    expect(plaid.mounts).toBe(0);
  });

  it("403 mfa_required_for_action points to Security settings", async () => {
    server.use(
      mockProblem("post", "/api/connections/link-token", problem(403, "mfa_required_for_action")),
    );
    const { user } = renderButton({ environment: "production" });
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    const link = await screen.findByRole("link", { name: "Open Security settings" });
    expect(link).toHaveAttribute("href", "/settings/security");
  });

  it("502 provider_unavailable asks to try again later", async () => {
    server.use(
      mockProblem("post", "/api/connections/link-token", problem(502, "provider_unavailable")),
    );
    const { user } = renderButton();
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("temporarily unavailable");
  });
});

describe("PlaidLinkButton: update mode", () => {
  it("sends the connection id and finishes with /reconnected, not /exchange", async () => {
    const tokenBodies: unknown[] = [];
    let reconnectedCalls = 0;
    server.use(
      http.post("/api/connections/link-token", async ({ request }) => {
        tokenBodies.push(await request.json());
        return HttpResponse.json(LINK_OK);
      }),
      http.post("/api/connections/:id/reconnected", ({ params }) => {
        expect(params.id).toBe(FIXTURE_CONNECTION_ID);
        reconnectedCalls += 1;
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const onLinked = vi.fn();
    const { user } = renderButton({ connectionId: FIXTURE_CONNECTION_ID, onLinked });
    await user.click(screen.getByRole("button", { name: "Link an account" }));
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalled();
    });
    succeed();
    await waitFor(() => {
      expect(onLinked).toHaveBeenCalledWith({
        mode: "reconnected",
        connectionId: FIXTURE_CONNECTION_ID,
        institutionName: null,
      });
    });
    expect(tokenBodies).toEqual([
      { provider: "plaid", environment: "sandbox", connectionId: FIXTURE_CONNECTION_ID },
    ]);
    expect(reconnectedCalls).toBe(1);
  });

  it("autoLaunch starts the flow once without a click", async () => {
    server.use(mockRoute("post", "/api/connections/link-token", 200, LINK_OK));
    renderButton({ connectionId: FIXTURE_CONNECTION_ID, autoLaunch: true });
    await waitFor(() => {
      expect(plaid.open).toHaveBeenCalledTimes(1);
    });
  });
});
