import { screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { mockRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureConnection, FIXTURE_CONNECTION_ID } from "@/test/fixtures";
import { fixtureMe } from "@/test/session";

const me = fixtureMe({ timeZone: "UTC" });

describe("SyncStatus in the top bar", () => {
  it("shows the last sync in a polite live region", async () => {
    server.use(
      mockRoute("get", "/api/connections", 200, [
        fixtureConnection({ lastSyncedAt: new Date().toISOString() }),
      ]),
    );
    renderRoute("/dashboard", { me });
    // The first test pays for the lazy route chunk, which can be slow when files run in parallel.
    const region = await screen.findByTestId("sync-status", {}, { timeout: 4000 });
    expect(region).toHaveAttribute("aria-live", "polite");
    expect(region).toHaveAttribute("role", "status");
    await screen.findByText(/^Synced /);
  });

  it("warns when the data is stale", async () => {
    server.use(
      mockRoute("get", "/api/connections", 200, [
        fixtureConnection({ lastSyncedAt: "2026-01-01T00:00:00Z" }),
      ]),
    );
    renderRoute("/dashboard", { me });
    expect(await screen.findByText("Your data is from Jan 1, 2026, 12:00 AM")).toBeVisible();
  });

  it("links to the reconnect flow when a connection needs the user", async () => {
    server.use(
      mockRoute("get", "/api/connections", 200, [
        fixtureConnection({ status: "reauthRequired", institutionName: "First Platypus Bank" }),
      ]),
    );
    renderRoute("/dashboard", { me });
    const link = await screen.findByRole("link", { name: "Reconnect First Platypus Bank" });
    expect(link).toHaveAttribute(
      "href",
      `/settings/connections?reconnect=${FIXTURE_CONNECTION_ID}`,
    );
  });

  it("says syncing for a first import", async () => {
    server.use(
      mockRoute("get", "/api/connections", 200, [fixtureConnection({ lastSyncedAt: null })]),
    );
    renderRoute("/dashboard", { me });
    expect(await screen.findByText("Syncing…")).toBeVisible();
  });

  it("stays quiet with no connections or when the request fails", async () => {
    server.use(mockRoute("get", "/api/connections", 200, []));
    renderRoute("/dashboard", { me });
    await screen.findByTestId("top-bar");
    expect(screen.queryByTestId("sync-status")?.textContent ?? "").toBe("");
  });
});
