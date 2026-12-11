import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { mockRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

describe("UserMenu", () => {
  it("shows the user and signs out to the sign-in page with a notice", async () => {
    server.use(mockRoute("post", "/api/auth/logout", 204, null));
    const me = fixtureMe();
    const { user, router } = renderRoute("/dashboard", { me });
    await user.click(await screen.findByTestId("user-menu-trigger"));
    expect(await screen.findByText(me.email)).toBeVisible();
    expect(screen.getByRole("menuitem", { name: "Settings" })).toHaveAttribute(
      "href",
      "/settings/profile",
    );
    await user.click(screen.getByRole("menuitem", { name: "Sign out" }));
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/login");
    });
    expect(router.state.location.search).toContain("notice=signed-out");
  });
});
