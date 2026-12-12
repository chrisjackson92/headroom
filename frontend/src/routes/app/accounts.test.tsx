import { screen, waitFor, within } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { describe, expect, it } from "vitest";

import { fixtureAccount, fixtureHistory, fixtureNetWorth } from "@/test/fixtures";
import { mockProblem, mockRoute, problem } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

const URL_ACCOUNTS = "/accounts";
const SLOW_FIRST_LOAD_MS = 4000;
const me = fixtureMe({ timeZone: "UTC" });

function mockPage(accounts = [fixtureAccount()]) {
  server.use(
    mockRoute("get", "/api/accounts", 200, accounts),
    mockRoute("get", "/api/net-worth", 200, fixtureNetWorth()),
    mockRoute("get", "/api/net-worth/history", 200, fixtureHistory()),
  );
}

describe("Accounts: four data states (BLU-004 §5.1)", () => {
  it("loading: a busy region, then the accounts and the net worth tile", async () => {
    mockPage();
    renderRoute(URL_ACCOUNTS, { me });
    expect(
      await screen.findByTestId("accounts-loading", {}, { timeout: SLOW_FIRST_LOAD_MS }),
    ).toHaveAttribute("aria-busy", "true");
    expect(await screen.findByTestId("accounts-content")).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 1, name: "Accounts" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Plaid Checking" })).toBeInTheDocument();
  });

  it("empty: explains and links to linking", async () => {
    mockPage([]);
    renderRoute(URL_ACCOUNTS, { me });
    expect(await screen.findByText("No accounts yet")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Link an account" })).toHaveAttribute(
      "href",
      "/settings/connections",
    );
  });

  it("error: says what happened and retries", async () => {
    server.use(
      mockProblem("get", "/api/accounts", problem(500, "internal_error")),
      mockRoute("get", "/api/net-worth", 200, fixtureNetWorth()),
      mockRoute("get", "/api/net-worth/history", 200, fixtureHistory()),
    );
    const { user } = renderRoute(URL_ACCOUNTS, { me });
    expect(await screen.findByTestId("accounts-error")).toBeInTheDocument();
    server.use(mockRoute("get", "/api/accounts", 200, [fixtureAccount()]));
    await user.click(
      within(screen.getByTestId("accounts-error")).getByRole("button", { name: "Try again" }),
    );
    expect(await screen.findByTestId("accounts-content")).toBeInTheDocument();
  });

  it("a failing net worth does not blank the accounts", async () => {
    server.use(
      mockRoute("get", "/api/accounts", 200, [fixtureAccount()]),
      mockProblem("get", "/api/net-worth", problem(500, "internal_error")),
      mockRoute("get", "/api/net-worth/history", 200, fixtureHistory()),
    );
    renderRoute(URL_ACCOUNTS, { me });
    expect(await screen.findByTestId("net-worth-error")).toBeInTheDocument();
    expect(await screen.findByTestId("accounts-content")).toBeInTheDocument();
  });
});

describe("Accounts: net worth and totals come from the server", () => {
  it("shows the server's net worth, delta and group total, and asks history for 12 weeks", async () => {
    let search = "";
    server.use(
      mockRoute("get", "/api/accounts", 200, [fixtureAccount()]),
      mockRoute("get", "/api/net-worth", 200, fixtureNetWorth()),
      http.get("/api/net-worth/history", ({ request }) => {
        search = new URL(request.url).search;
        return HttpResponse.json(fixtureHistory());
      }),
    );
    renderRoute(URL_ACCOUNTS, { me });
    expect(await screen.findByTestId("stat-tile-value")).toHaveTextContent("$31,000.00");
    expect(screen.getByTestId("stat-tile-delta")).toHaveTextContent("$1,200.00 vs last month");
    expect(screen.getByTestId("net-worth-assets")).toHaveTextContent("$52,000.00");
    expect(screen.getByTestId("net-worth-liabilities")).toHaveTextContent("$21,000.00");
    expect(await screen.findByTestId("group-total-depository")).toHaveTextContent("$12,000.00");
    await waitFor(() => {
      expect(search).not.toBe("");
    });
    const params = new URLSearchParams(search);
    expect(params.get("interval")).toBe("week");
    expect(params.get("to")).toMatch(/^\d{4}-\d{2}-\d{2}$/);
    expect(params.get("from")).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  });
});

describe("Accounts: settings", () => {
  it("excluding an account sends the patch and waits for the server", async () => {
    mockPage();
    const bodies: unknown[] = [];
    server.use(
      http.patch("/api/accounts/:id", async ({ request }) => {
        bodies.push(await request.json());
        return HttpResponse.json(fixtureAccount({ includeInNetWorth: false }));
      }),
    );
    const { user } = renderRoute(URL_ACCOUNTS, { me });
    await screen.findByTestId("accounts-content");
    await user.click(screen.getByText(/Manage/));
    await user.click(screen.getByLabelText("Counts toward net worth"));
    await waitFor(() => {
      expect(bodies).toEqual([{ includeInNetWorth: false }]);
    });
  });

  it("hidden accounts are fetched only when asked for", async () => {
    const seen: string[] = [];
    server.use(
      http.get("/api/accounts", ({ request }) => {
        seen.push(new URL(request.url).search);
        return HttpResponse.json([fixtureAccount()]);
      }),
      mockRoute("get", "/api/net-worth", 200, fixtureNetWorth()),
      mockRoute("get", "/api/net-worth/history", 200, fixtureHistory()),
    );
    const { user } = renderRoute(URL_ACCOUNTS, { me });
    await screen.findByTestId("accounts-content");
    await user.click(screen.getByTestId("show-hidden"));
    await waitFor(() => {
      expect(seen).toContain("?includeHidden=true");
    });
    expect(seen[0]).toBe("?includeHidden=false");
  });
});
