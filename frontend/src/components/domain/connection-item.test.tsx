import { screen, waitFor } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { MemoryRouter } from "react-router";
import { toast } from "sonner";
import { describe, expect, it, vi } from "vitest";

import { qk } from "@/lib/api/query-keys";
import { fixtureConnection } from "@/test/fixtures";
import { mockProblem, mockRoute, problem } from "@/test/msw-typed";
import { renderWithProviders } from "@/test/render";
import { server } from "@/test/server";

import { ConnectionItem } from "./connection-item";

function renderItem(connection = fixtureConnection()) {
  return renderWithProviders(
    <MemoryRouter>
      <ul>
        <ConnectionItem connection={connection} timeZone="America/New_York" />
      </ul>
    </MemoryRouter>,
  );
}

describe("ConnectionItem (T-044)", () => {
  it("shows the institution, an icon-and-words status, last synced and its accounts", () => {
    renderItem();
    expect(screen.getByRole("heading", { name: "First Platypus Bank" })).toBeInTheDocument();
    expect(screen.getByText("Sandbox")).toBeInTheDocument();
    expect(screen.getByTestId("connection-item-status")).toHaveTextContent("Connected");
    expect(screen.getByTestId("connection-item-status").querySelector("svg")).toBeInTheDocument();
    expect(screen.getByText(/Your data is from Dec 10, 2026/)).toBeInTheDocument();
    const accounts = screen.getByRole("list", { name: "Accounts at First Platypus Bank" });
    expect(accounts).toHaveTextContent("Plaid Checking ending 0000");
  });

  it("says a connection has not synced yet", () => {
    renderItem(fixtureConnection({ lastSyncedAt: null }));
    expect(screen.getByText("Not synced yet")).toBeInTheDocument();
  });

  it("an active connection offers Sync now and Disconnect, not Reconnect", () => {
    renderItem();
    expect(screen.getByRole("button", { name: /Sync now/ })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Disconnect/ })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Reconnect/ })).not.toBeInTheDocument();
  });

  it("a connection that needs reauth shows its server message and Reconnect, not Sync", () => {
    renderItem(
      fixtureConnection({
        status: "reauthRequired",
        statusMessage: "Your bank needs you to sign in again.",
      }),
    );
    expect(screen.getByTestId("connection-item-status")).toHaveTextContent("Needs reconnecting");
    expect(screen.getByTestId("connection-item-message")).toHaveTextContent(
      "Your bank needs you to sign in again.",
    );
    expect(screen.getByRole("button", { name: /Reconnect/ })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Sync now/ })).not.toBeInTheDocument();
  });

  it("a disconnected connection has no actions", () => {
    renderItem(fixtureConnection({ status: "disconnected" }));
    expect(screen.queryByRole("button")).not.toBeInTheDocument();
  });
});

describe("SyncButton", () => {
  it("starts a sync and acknowledges it", async () => {
    const success = vi.spyOn(toast, "success").mockReturnValue(1);
    server.use(
      mockRoute("post", "/api/connections/{id}/sync", 202, { message: "Sync started." }),
      mockRoute("get", "/api/connections", 200, [fixtureConnection()]),
    );
    const { user } = renderItem();
    await user.click(screen.getByRole("button", { name: /Sync now/ }));
    await waitFor(() => {
      expect(success).toHaveBeenCalledWith(expect.stringContaining("First Platypus Bank"));
    });
    expect(screen.getByTestId("sync-button-status")).toHaveTextContent("Sync started.");
  });

  it("429 disables the button for the server's Retry-After window", async () => {
    server.use(
      mockProblem("post", "/api/connections/{id}/sync", problem(429, "rate_limited"), {
        "Retry-After": "1800",
      }),
      mockRoute("get", "/api/connections", 200, [fixtureConnection()]),
    );
    const { user } = renderItem();
    await user.click(screen.getByRole("button", { name: /Sync now/ }));
    await waitFor(() => {
      expect(screen.getByRole("button", { name: /Sync now/ })).toBeDisabled();
    });
    expect(screen.getByTestId("sync-button-status")).toHaveTextContent(
      "You can sync again in 30 minutes.",
    );
  });

  it("409 connection_reauth_required explains and refreshes the list", async () => {
    server.use(
      mockProblem("post", "/api/connections/{id}/sync", problem(409, "connection_reauth_required")),
    );
    const { user, queryClient } = renderItem();
    const invalidate = vi.spyOn(queryClient, "invalidateQueries");
    await user.click(screen.getByRole("button", { name: /Sync now/ }));
    await waitFor(() => {
      expect(screen.getByTestId("sync-button-status")).toHaveTextContent("needs to be reconnected");
    });
    expect(invalidate).toHaveBeenCalledWith({ queryKey: qk.connections.all });
  });
});

describe("DisconnectDialog (BLU-006 §14 #3, #5)", () => {
  it("needs an explicit confirmation and defaults to keeping history", async () => {
    const modes: (string | null)[] = [];
    const success = vi.spyOn(toast, "success").mockReturnValue(1);
    server.use(
      http.delete("/api/connections/:id", ({ request }) => {
        modes.push(new URL(request.url).searchParams.get("mode"));
        return new HttpResponse(null, { status: 204 });
      }),
      mockRoute("get", "/api/connections", 200, []),
    );
    const { user } = renderItem();
    await user.click(screen.getByRole("button", { name: /Disconnect/ }));
    expect(modes).toEqual([]);
    expect(screen.getByRole("heading", { name: "Disconnect First Platypus Bank?" })).toBeVisible();
    expect(screen.getByRole("radio", { name: "Keep my history" })).toBeChecked();
    await user.click(screen.getByRole("button", { name: "Disconnect First Platypus Bank" }));
    await waitFor(() => {
      expect(modes).toEqual(["keepHistory"]);
    });
    expect(success).toHaveBeenCalledWith("Disconnected First Platypus Bank. Your history is kept.");
  });

  it("deleting data is a deliberate, irreversible-labelled choice", async () => {
    const modes: (string | null)[] = [];
    server.use(
      http.delete("/api/connections/:id", ({ request }) => {
        modes.push(new URL(request.url).searchParams.get("mode"));
        return new HttpResponse(null, { status: 204 });
      }),
      mockRoute("get", "/api/connections", 200, []),
    );
    const { user } = renderItem();
    await user.click(screen.getByRole("button", { name: /Disconnect/ }));
    await user.click(screen.getByRole("radio", { name: "Also delete its data" }));
    expect(screen.getByRole("radio", { name: "Also delete its data" })).toHaveAccessibleDescription(
      /can’t be undone/,
    );
    await user.click(screen.getByRole("button", { name: "Disconnect First Platypus Bank" }));
    await waitFor(() => {
      expect(modes).toEqual(["deleteData"]);
    });
  });

  it("cancel closes without calling the API and resets the choice", async () => {
    const { user } = renderItem();
    await user.click(screen.getByRole("button", { name: /Disconnect/ }));
    await user.click(screen.getByRole("radio", { name: "Also delete its data" }));
    await user.click(screen.getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: /Disconnect/ }));
    expect(screen.getByRole("radio", { name: "Keep my history" })).toBeChecked();
  });

  it("a failure keeps the dialog open and says why", async () => {
    server.use(mockProblem("delete", "/api/connections/{id}", problem(500, "internal_error")));
    const { user } = renderItem();
    await user.click(screen.getByRole("button", { name: /Disconnect/ }));
    await user.click(screen.getByRole("button", { name: "Disconnect First Platypus Bank" }));
    expect(await screen.findByTestId("disconnect-error")).toHaveTextContent("Something went wrong");
    expect(screen.getByRole("dialog")).toBeVisible();
  });
});
