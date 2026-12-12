import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { qk } from "@/lib/api/query-keys";
import { mockProblem, mockRoute, problem, recordRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

const URL_SECURITY = "/settings/security";
const SLOW_FIRST_LOAD_MS = 6000;

function baseHandlers(mfaEnabled: boolean) {
  return [
    mockRoute("get", "/api/me/mfa", 200, { enabled: mfaEnabled, recoveryCodesRemaining: 0 }),
    mockRoute("get", "/api/me/security-events", 200, { items: [], nextCursor: null }),
  ];
}

async function openDialog(user: ReturnType<typeof renderRoute>["user"]) {
  const open = await screen.findByTestId(
    "delete-account-open",
    {},
    { timeout: SLOW_FIRST_LOAD_MS },
  );
  await user.click(open);
  return within(await screen.findByTestId("delete-account-dialog"));
}

describe("Security › delete account (T-048)", () => {
  it("explains the consequences before anything can be clicked", async () => {
    server.use(...baseHandlers(false));
    renderRoute(URL_SECURITY);
    const section = await screen.findByTestId(
      "delete-account",
      {},
      { timeout: SLOW_FIRST_LOAD_MS },
    );
    expect(within(section).getByText(/can’t bring any of it back/)).toBeVisible();
    expect(within(section).getByText(/disconnected/)).toBeVisible();
    expect(screen.getByTestId("delete-account-open")).toBeEnabled();
  });

  it("cannot be submitted until password and the typed word are in", async () => {
    server.use(...baseHandlers(false));
    const { user } = renderRoute(URL_SECURITY);
    const dialog = await openDialog(user);
    const confirm = dialog.getByTestId("delete-account-confirm");
    expect(confirm).toBeDisabled();
    await user.type(dialog.getByLabelText("Your password"), "my password here");
    expect(confirm).toBeDisabled();
    await user.type(dialog.getByLabelText("Type DELETE to confirm"), "delete");
    expect(confirm).toBeDisabled();
    await user.clear(dialog.getByLabelText("Type DELETE to confirm"));
    await user.type(dialog.getByLabelText("Type DELETE to confirm"), "DELETE");
    expect(confirm).toBeEnabled();
  });

  it("without MFA there is no code field and the body is just the password", async () => {
    const del = recordRoute("delete", "/api/me", 204, null);
    server.use(...baseHandlers(false), del.handler);
    const { user } = renderRoute(URL_SECURITY);
    const dialog = await openDialog(user);
    expect(dialog.queryByLabelText("Authenticator code")).not.toBeInTheDocument();
    await user.type(dialog.getByLabelText("Your password"), "my password here");
    await user.type(dialog.getByLabelText("Type DELETE to confirm"), "DELETE");
    await user.click(dialog.getByTestId("delete-account-confirm"));
    await waitFor(() => {
      expect(del.bodies).toEqual([{ password: "my password here" }]);
    });
  });

  it("with MFA a code is required, sent without spaces, and success signs out to the landing page", async () => {
    const del = recordRoute("delete", "/api/me", 204, null);
    server.use(...baseHandlers(true), del.handler);
    const { user, router, queryClient } = renderRoute(URL_SECURITY, {
      me: fixtureMe({ mfaEnabled: true }),
    });
    const dialog = await openDialog(user);
    await user.type(dialog.getByLabelText("Your password"), "my password here");
    await user.type(dialog.getByLabelText("Type DELETE to confirm"), "DELETE");
    expect(dialog.getByTestId("delete-account-confirm")).toBeDisabled();
    await user.type(dialog.getByLabelText(/Authenticator code/), "123 456");
    await user.click(dialog.getByTestId("delete-account-confirm"));
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/");
    });
    expect(del.bodies).toEqual([{ password: "my password here", code: "123456" }]);
    await waitFor(() => {
      expect(queryClient.getQueryData(qk.auth.me())).toBeNull();
    });
    expect(router.state.location.pathname).toBe("/");
  });

  it("a malformed code is a client error and nothing is sent", async () => {
    const del = recordRoute("delete", "/api/me", 204, null);
    server.use(...baseHandlers(true), del.handler);
    const { user } = renderRoute(URL_SECURITY, { me: fixtureMe({ mfaEnabled: true }) });
    const dialog = await openDialog(user);
    await user.type(dialog.getByLabelText("Your password"), "my password here");
    await user.type(dialog.getByLabelText("Type DELETE to confirm"), "DELETE");
    await user.type(dialog.getByLabelText(/Authenticator code/), "12");
    await user.click(dialog.getByTestId("delete-account-confirm"));
    expect((await screen.findAllByText("The code must be 6 digits")).length).toBeGreaterThan(0);
    expect(del.bodies).toEqual([]);
  });

  it("a wrong password is shown in the form and does NOT end the session", async () => {
    server.use(
      ...baseHandlers(false),
      mockProblem("delete", "/api/me", problem(401, "invalid_credentials")),
    );
    const { user, router } = renderRoute(URL_SECURITY);
    const dialog = await openDialog(user);
    await user.type(dialog.getByLabelText("Your password"), "wrong password!!");
    await user.type(dialog.getByLabelText("Type DELETE to confirm"), "DELETE");
    await user.click(dialog.getByTestId("delete-account-confirm"));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent(
      "Your password isn’t right",
    );
    expect(router.state.location.pathname).toBe(URL_SECURITY);
    expect(screen.getByTestId("delete-account-dialog")).toBeVisible();
  });

  it("the demo user sees it disabled, with the explanation", async () => {
    server.use(...baseHandlers(false));
    renderRoute(URL_SECURITY, { me: fixtureMe({ isDemo: true }) });
    const open = await screen.findByTestId(
      "delete-account-open",
      {},
      { timeout: SLOW_FIRST_LOAD_MS },
    );
    expect(open).toBeDisabled();
    expect(within(screen.getByTestId("delete-account")).getByTestId("demo-notice")).toBeVisible();
  });

  it("Cancel closes the dialog without calling the API", async () => {
    const del = recordRoute("delete", "/api/me", 204, null);
    server.use(...baseHandlers(false), del.handler);
    const { user } = renderRoute(URL_SECURITY);
    const dialog = await openDialog(user);
    await user.click(dialog.getByRole("button", { name: "Cancel" }));
    await waitFor(() => {
      expect(screen.queryByTestId("delete-account-dialog")).not.toBeInTheDocument();
    });
    expect(del.bodies).toEqual([]);
  });
});
