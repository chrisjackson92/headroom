import { screen, waitFor, within } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { describe, expect, it } from "vitest";

import { fixtureAccount, fixtureHistory, fixtureNetWorth } from "@/test/fixtures";
import { mockProblem, mockRoute, problem } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

const me = fixtureMe({ timeZone: "UTC" });
const SLOW_FIRST_LOAD_MS = 6000;

/** Records the query string of every history request, newest last. */
function mockPage(points = fixtureHistory()) {
  const searches: string[] = [];
  server.use(
    mockRoute("get", "/api/accounts", 200, [fixtureAccount()]),
    mockRoute("get", "/api/net-worth", 200, fixtureNetWorth()),
    http.get("/api/net-worth/history", ({ request }) => {
      searches.push(new URL(request.url).search);
      return HttpResponse.json(points);
    }),
  );
  return searches;
}

async function openTable(user: ReturnType<typeof renderRoute>["user"]) {
  const frame = await screen.findByTestId("net-worth-history", {}, { timeout: SLOW_FIRST_LOAD_MS });
  await user.click(within(frame).getByTestId("net-worth-history-view-toggle"));
  return within(await screen.findByTestId("net-worth-history-table"));
}

describe("Net worth history (T-047)", () => {
  it("asks for the default year explicitly: from, to and a weekly interval", async () => {
    const searches = mockPage();
    renderRoute("/accounts", { me });
    await screen.findByTestId("net-worth-history", {}, { timeout: SLOW_FIRST_LOAD_MS });
    const params = new URLSearchParams(searches.at(-1));
    expect(params.get("interval")).toBe("week");
    const from = params.get("from") ?? "";
    const to = params.get("to") ?? "";
    expect(Number(to.slice(0, 4)) - Number(from.slice(0, 4))).toBe(1);
    expect(screen.getByTestId("history-range-1y")).toHaveAttribute("aria-pressed", "true");
  });

  it("table view shows exactly the points the API returned", async () => {
    mockPage();
    const { user } = renderRoute("/accounts", { me });
    const table = await openTable(user);
    const rows = table.getAllByTestId("net-worth-history-table-row");
    expect(rows).toHaveLength(fixtureHistory().length);
    expect(rows.at(-1)).toHaveTextContent("$31,000.00");
    expect(rows[0]).toHaveTextContent("$28,500.00");
  });

  it("the range lives in the URL, is re-requested and defaults are not written", async () => {
    const searches = mockPage();
    const { user, router } = renderRoute("/accounts", { me });
    await screen.findByTestId("net-worth-history", {}, { timeout: SLOW_FIRST_LOAD_MS });
    await user.click(screen.getByTestId("history-range-5y"));
    await waitFor(() => {
      expect(router.state.location.search).toBe("?range=5y");
    });
    await waitFor(() => {
      expect(new URLSearchParams(searches.at(-1)).get("interval")).toBe("month");
    });
    expect(screen.getByTestId("history-range-5y")).toHaveAttribute("aria-pressed", "true");
    await user.click(screen.getByTestId("history-range-1y"));
    await waitFor(() => {
      expect(router.state.location.search).toBe("");
    });
  });

  it("opens from a shared link and ignores nonsense values", async () => {
    mockPage();
    renderRoute("/accounts?range=3m&view=split", { me });
    await screen.findByTestId("net-worth-history", {}, { timeout: SLOW_FIRST_LOAD_MS });
    expect(screen.getByTestId("history-range-3m")).toHaveAttribute("aria-pressed", "true");
    expect(screen.getByTestId("history-view-split")).toHaveAttribute("aria-pressed", "true");
  });

  it("falls back to the defaults for an unknown range or view", async () => {
    mockPage();
    renderRoute("/accounts?range=forever&view=pie", { me });
    await screen.findByTestId("net-worth-history", {}, { timeout: SLOW_FIRST_LOAD_MS });
    expect(screen.getByTestId("history-range-1y")).toHaveAttribute("aria-pressed", "true");
    expect(screen.getByTestId("history-view-net")).toHaveAttribute("aria-pressed", "true");
  });

  it("the toggle switches to assets and liabilities, and the table follows", async () => {
    mockPage();
    const { user, router } = renderRoute("/accounts", { me });
    await screen.findByTestId("net-worth-history", {}, { timeout: SLOW_FIRST_LOAD_MS });
    await user.click(screen.getByTestId("history-view-split"));
    expect(router.state.location.search).toBe("?view=split");
    const table = await openTable(user);
    expect(table.getByRole("columnheader", { name: "Assets" })).toBeVisible();
    expect(table.getByRole("columnheader", { name: "Liabilities" })).toBeVisible();
    expect(table.queryByRole("columnheader", { name: "Net worth" })).not.toBeInTheDocument();
    expect(table.getAllByTestId("net-worth-history-table-row").at(-1)).toHaveTextContent(
      "$52,000.00",
    );
  });

  it("no history yet: says so and keeps the range filter", async () => {
    mockPage([]);
    renderRoute("/accounts", { me });
    expect(
      await screen.findByTestId("net-worth-history-empty", {}, { timeout: SLOW_FIRST_LOAD_MS }),
    ).toHaveTextContent("no net worth history");
    expect(screen.getByTestId("history-range-1y")).toBeVisible();
  });

  it("a failing history shows its own error and leaves the accounts alone", async () => {
    server.use(
      mockRoute("get", "/api/accounts", 200, [fixtureAccount()]),
      mockRoute("get", "/api/net-worth", 200, fixtureNetWorth()),
      mockProblem("get", "/api/net-worth/history", problem(500, "internal_error")),
    );
    renderRoute("/accounts", { me });
    expect(
      await screen.findByTestId(
        "net-worth-history-data-error",
        {},
        { timeout: SLOW_FIRST_LOAD_MS },
      ),
    ).toBeVisible();
    expect(await screen.findByTestId("accounts-content")).toBeInTheDocument();
  });
});
