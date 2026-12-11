import { screen, within } from "@testing-library/react";
import type { RouteObject } from "react-router";
import { describe, expect, it, vi } from "vitest";

import { AppShell } from "@/components/layout/app-shell";
import { toApiError } from "@/lib/api/problem";
import { problem } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { fixtureMe } from "@/test/session";

import { NOT_FOUND_TITLE, PAGE_LIST, PAGES, pageUrl } from "./route-manifest";
import { RouteError } from "./route-error";

describe("route map (BLU-004 §6.1)", () => {
  it.each(PAGE_LIST.map((page) => [pageUrl(page), page.title, page.area] as const))(
    "%s renders its <h1> %s in the %s layout",
    async (url, title, area) => {
      renderRoute(url, { me: area === "public" ? null : fixtureMe({ isAdmin: area === "admin" }) });
      expect(
        await screen.findByRole("heading", { level: 1, name: title }, { timeout: 5000 }),
      ).toBeInTheDocument();
      expect(screen.getAllByRole("heading", { level: 1 })).toHaveLength(1);
      const layout = area === "public" ? "public-layout" : "app-shell";
      expect(screen.getByTestId(layout)).toBeInTheDocument();
      expect(screen.getByRole("main")).toHaveAttribute("id", "main-content");
    },
  );

  it("/budget without a month renders the budget page", async () => {
    renderRoute("/budget");
    expect(await screen.findByRole("heading", { level: 1, name: "Budget" })).toBeInTheDocument();
  });

  it("/settings redirects to /settings/profile", async () => {
    const { router } = renderRoute("/settings");
    expect(await screen.findByRole("heading", { level: 1, name: "Profile" })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe("/settings/profile");
  });

  it.each(["/nope", "/settings/nope"])("%s renders the not-found page", async (url) => {
    renderRoute(url, { me: null });
    expect(
      await screen.findByRole("heading", { level: 1, name: NOT_FOUND_TITLE }),
    ).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Go to dashboard" })).toHaveAttribute(
      "href",
      "/dashboard",
    );
  });

  it("sets the document title from the page heading", async () => {
    renderRoute(PAGES.goals.path);
    await screen.findByRole("heading", { level: 1, name: "Goals" });
    expect(document.title).toBe("Goals · Headroom");
  });
});

describe("app shell (BLU-004 §6.2, BLU-006 §8)", () => {
  it("has the skip link first and both navigations", async () => {
    renderRoute(PAGES.dashboard.path);
    await screen.findByRole("heading", { level: 1, name: "Dashboard" });
    const shell = screen.getByTestId("app-shell");
    const firstLink = within(shell).getAllByRole("link")[0];
    expect(firstLink).toHaveTextContent("Skip to main content");
    expect(within(screen.getByTestId("sidebar")).getAllByRole("link")).toHaveLength(9);
    expect(screen.getByTestId("tab-nav-dashboard")).toHaveAttribute("aria-current", "page");
  });

  it("skip link moves focus to main", async () => {
    const { user } = renderRoute(PAGES.dashboard.path);
    await screen.findByRole("heading", { level: 1, name: "Dashboard" });
    await user.click(screen.getByTestId("skip-link"));
    expect(screen.getByRole("main")).toHaveFocus();
  });

  it("moves focus to the new page <h1> after navigation, not on first load", async () => {
    const { user } = renderRoute(PAGES.dashboard.path);
    const first = await screen.findByRole("heading", { level: 1, name: "Dashboard" });
    expect(first).not.toHaveFocus();
    await user.click(screen.getByTestId("nav-goals"));
    const heading = await screen.findByRole("heading", { level: 1, name: "Goals" });
    expect(heading).toHaveFocus();
  });

  it("opens the More menu on mobile with the remaining destinations", async () => {
    const { user } = renderRoute(PAGES.dashboard.path);
    await screen.findByRole("heading", { level: 1, name: "Dashboard" });
    await user.click(screen.getByTestId("tab-more"));
    const menu = await screen.findByRole("menu");
    expect(
      within(menu)
        .getAllByRole("menuitem")
        .map((item) => item.textContent),
    ).toEqual(["Accounts", "Goals", "Recurring", "Settings"]);
  });
});

describe("per-route error boundary (BLU-004 §8)", () => {
  function Boom(): never {
    throw toApiError(500, problem(500, "internal_error", { traceId: "trace-123" }));
  }
  const routes: RouteObject[] = [
    {
      path: "/",
      Component: AppShell,
      children: [{ path: "broken", Component: Boom, ErrorBoundary: RouteError }],
    },
  ];

  it("keeps the shell, shows a generic message with the traceId and a reload action", async () => {
    vi.spyOn(console, "error").mockImplementation(() => undefined);
    renderRoute("/broken", { routes });
    expect(
      await screen.findByRole("heading", { level: 1, name: "Something went wrong" }),
    ).toBeInTheDocument();
    expect(screen.getByTestId("app-shell")).toBeInTheDocument();
    expect(screen.getByTestId("route-error-trace")).toHaveTextContent("trace-123");
    expect(screen.getByRole("button", { name: "Reload page" })).toBeInTheDocument();
  });

  it("renders not-found for a 404 ApiError", async () => {
    vi.spyOn(console, "error").mockImplementation(() => undefined);
    function Missing(): never {
      throw toApiError(404, problem(404, "not_found"));
    }
    renderRoute("/missing", {
      routes: [
        {
          path: "/",
          Component: AppShell,
          children: [{ path: "missing", Component: Missing, ErrorBoundary: RouteError }],
        },
      ],
    });
    expect(
      await screen.findByRole("heading", { level: 1, name: NOT_FOUND_TITLE }),
    ).toBeInTheDocument();
  });

  it("reload calls window.location.reload", async () => {
    vi.spyOn(console, "error").mockImplementation(() => undefined);
    const reload = vi.fn();
    const { user } = renderRoute("/broken", { routes });
    const button = await screen.findByRole("button", { name: "Reload page" });
    vi.spyOn(window, "location", "get").mockReturnValue({ reload } as unknown as Location);
    await user.click(button);
    expect(reload).toHaveBeenCalledTimes(1);
  });
});
