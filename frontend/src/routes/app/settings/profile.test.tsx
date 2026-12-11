import { screen, waitFor } from "@testing-library/react";
import { toast } from "sonner";
import { afterEach, describe, expect, it, vi } from "vitest";

import { qk } from "@/lib/api/query-keys";
import type { MeDto } from "@/lib/api/types";
import { mockProblem, problem, recordRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

afterEach(() => {
  vi.restoreAllMocks();
});

describe("Settings › Profile (T-031)", () => {
  it("shows the current name and time zone", async () => {
    renderRoute("/settings/profile");
    expect(await screen.findByLabelText("Display name")).toHaveValue("Ada");
    expect(screen.getByLabelText("Time zone")).toHaveValue("America/New_York");
  });

  it("saves, acknowledges immediately and updates the cached user", async () => {
    const saved = fixtureMe({ displayName: "Ada L.", timeZone: "Europe/London" });
    const patch = recordRoute("patch", "/api/me", 200, saved);
    server.use(patch.handler);
    const { user, queryClient } = renderRoute("/settings/profile");
    const name = await screen.findByLabelText("Display name");
    await user.clear(name);
    await user.type(name, "Ada L.");
    const zone = screen.getByLabelText("Time zone");
    await user.clear(zone);
    await user.type(zone, "Europe/London");
    await user.click(screen.getByRole("button", { name: "Save profile" }));
    expect(await screen.findByText("Profile saved")).toBeVisible();
    await waitFor(() => {
      expect(patch.bodies).toEqual([{ displayName: "Ada L.", timeZone: "Europe/London" }]);
    });
    await waitFor(() => {
      expect(queryClient.getQueryData<MeDto>(qk.auth.me())?.displayName).toBe("Ada L.");
    });
  });

  it("rejects a time zone outside the list before calling the API", async () => {
    const patch = recordRoute("patch", "/api/me", 200, fixtureMe());
    server.use(patch.handler);
    const { user } = renderRoute("/settings/profile");
    const zone = await screen.findByLabelText("Time zone");
    await user.clear(zone);
    await user.type(zone, "Mars/Olympus");
    await user.click(screen.getByRole("button", { name: "Save profile" }));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent("Choose a time zone");
    expect(patch.bodies).toHaveLength(0);
  });

  it("server 422 rolls back, dismisses the toast and shows the summary", async () => {
    server.use(
      mockProblem(
        "patch",
        "/api/me",
        problem(422, "validation_failed", { errors: { displayName: ["Name is not allowed."] } }),
      ),
    );
    const dismiss = vi.spyOn(toast, "dismiss");
    const { user, queryClient } = renderRoute("/settings/profile");
    const name = await screen.findByLabelText("Display name");
    await user.clear(name);
    await user.type(name, "Bad");
    await user.click(screen.getByRole("button", { name: "Save profile" }));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent("Name is not allowed.");
    expect(screen.getByTestId("displayName-error")).toBeVisible();
    // The dismissal animation is timer-driven; asserting the call keeps this deterministic.
    expect(dismiss).toHaveBeenCalledTimes(1);
    expect(queryClient.getQueryData<MeDto>(qk.auth.me())?.displayName).toBe("Ada");
  });
});
