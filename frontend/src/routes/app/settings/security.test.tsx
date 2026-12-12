import { screen, waitFor, within } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { afterEach, describe, expect, it, vi } from "vitest";

import { mockProblem, mockRoute, problem, recordRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

import { DEMO_RESTRICTED_NOTICE } from "./security-sections/demo-notice";
import { eventLabel } from "./security-sections/security-events";

const URL_ = "/settings/security";
const CODES = ["aaaaa-11111", "bbbbb-22222"];
const EMPTY_EVENTS = { items: [], nextCursor: null };

afterEach(() => {
  vi.restoreAllMocks();
});

function baseHandlers(mfa = { enabled: false, recoveryCodesRemaining: 0 }) {
  return [
    mockRoute("get", "/api/me/mfa", 200, mfa),
    mockRoute("get", "/api/me/security-events", 200, EMPTY_EVENTS),
  ];
}

describe("Security › change password (T-032)", () => {
  it("a wrong current password is shown inline and does NOT end the session", async () => {
    server.use(
      ...baseHandlers(),
      mockProblem("post", "/api/me/change-password", problem(401, "invalid_credentials")),
    );
    const { user, router } = renderRoute(URL_);
    await user.type(await screen.findByLabelText("Current password"), "wrong password!!");
    await user.type(screen.getByLabelText("New password"), "a brand new passphrase");
    await user.click(screen.getByRole("button", { name: "Change password" }));
    expect(await screen.findByTestId("currentPassword-error")).toHaveTextContent(
      "Your current password isn’t right",
    );
    expect(router.state.location.pathname).toBe(URL_);
    expect(screen.getByTestId("error-summary")).toHaveFocus();
  });

  it("changes the password and clears the form", async () => {
    const change = recordRoute("post", "/api/me/change-password", 204, null);
    server.use(...baseHandlers(), change.handler);
    const { user } = renderRoute(URL_);
    await user.type(await screen.findByLabelText("Current password"), "old password here");
    await user.type(screen.getByLabelText("New password"), "a brand new passphrase");
    await user.click(screen.getByRole("button", { name: "Change password" }));
    expect(await screen.findByText(/Your other devices have been signed out/)).toBeVisible();
    expect(change.bodies).toEqual([
      { currentPassword: "old password here", newPassword: "a brand new passphrase" },
    ]);
    expect(screen.getByLabelText("New password")).toHaveValue("");
  });

  it("maps a 422 (breached password) onto the new password field", async () => {
    server.use(
      ...baseHandlers(),
      mockProblem(
        "post",
        "/api/me/change-password",
        problem(422, "validation_failed", { errors: { newPassword: ["Found in a data breach."] } }),
      ),
    );
    const { user } = renderRoute(URL_);
    await user.type(await screen.findByLabelText("Current password"), "old password here");
    await user.type(screen.getByLabelText("New password"), "a brand new passphrase");
    await user.click(screen.getByRole("button", { name: "Change password" }));
    expect(await screen.findByTestId("newPassword-error")).toHaveTextContent("data breach");
  });
});

describe("Security › two-step verification (T-032)", () => {
  it("enrols: QR and manual key, then recovery codes once, never persisted", async () => {
    const setItem = vi.spyOn(Storage.prototype, "setItem");
    let enabled = false;
    server.use(
      http.get("/api/me/mfa", () =>
        HttpResponse.json({ enabled, recoveryCodesRemaining: enabled ? 10 : 0 }),
      ),
      mockRoute("get", "/api/me/security-events", 200, EMPTY_EVENTS),
      mockRoute("post", "/api/me/mfa/setup", 200, {
        sharedKey: "JBSWY3DPEHPK3PXP",
        authenticatorUri: "otpauth://totp/Headroom:ada?secret=JBSWY3DPEHPK3PXP&issuer=Headroom",
      }),
      http.post("/api/me/mfa/enable", () => {
        enabled = true;
        return HttpResponse.json({ recoveryCodes: CODES });
      }),
    );
    const { user } = renderRoute(URL_);
    await user.click(await screen.findByTestId("mfa-start"));
    expect(await screen.findByTestId("mfa-shared-key")).toHaveTextContent("JBSWY3DPEHPK3PXP");
    expect(within(screen.getByTestId("mfa-qr")).getByTitle(/QR code/)).toBeInTheDocument();

    await user.type(screen.getByLabelText("Authenticator code"), "123 456");
    await user.click(screen.getByRole("button", { name: "Turn on two-step verification" }));

    const dialog = await screen.findByTestId("recovery-codes-dialog");
    expect(
      within(dialog)
        .getAllByRole("listitem")
        .map((i) => i.textContent),
    ).toEqual(CODES);
    await user.click(screen.getByTestId("recovery-codes-done"));
    await waitFor(() => {
      expect(screen.queryByTestId("recovery-codes-dialog")).not.toBeInTheDocument();
    });
    // Gone from the DOM, and nothing was written to storage at any point.
    expect(screen.queryByText("aaaaa-11111")).not.toBeInTheDocument();
    expect(screen.queryByText("JBSWY3DPEHPK3PXP")).not.toBeInTheDocument();
    expect(setItem).not.toHaveBeenCalled();
    expect(JSON.stringify(window.localStorage)).not.toContain("aaaaa");
    expect(JSON.stringify(window.sessionStorage)).not.toContain("aaaaa");
    expect(await screen.findByTestId("mfa-enabled")).toHaveTextContent("10 recovery codes left");
  });

  it("shows a code error inline", async () => {
    server.use(
      ...baseHandlers(),
      mockRoute("post", "/api/me/mfa/setup", 200, {
        sharedKey: "KEY",
        authenticatorUri: "otpauth://totp/x?secret=KEY",
      }),
      mockProblem(
        "post",
        "/api/me/mfa/enable",
        problem(422, "validation_failed", { errors: { code: ["That code isn’t right."] } }),
      ),
    );
    const { user } = renderRoute(URL_);
    await user.click(await screen.findByTestId("mfa-start"));
    await user.type(await screen.findByLabelText("Authenticator code"), "000000");
    await user.click(screen.getByRole("button", { name: "Turn on two-step verification" }));
    expect(await screen.findByTestId("code-error")).toHaveTextContent("That code isn’t right.");
  });

  it("cancel drops the secret", async () => {
    server.use(
      ...baseHandlers(),
      mockRoute("post", "/api/me/mfa/setup", 200, {
        sharedKey: "SECRETKEY",
        authenticatorUri: "otpauth://totp/x?secret=SECRETKEY",
      }),
    );
    const { user } = renderRoute(URL_);
    await user.click(await screen.findByTestId("mfa-start"));
    await screen.findByText("SECRETKEY");
    await user.click(screen.getByTestId("mfa-cancel"));
    expect(screen.queryByText("SECRETKEY")).not.toBeInTheDocument();
    expect(screen.getByTestId("mfa-start")).toBeInTheDocument();
  });

  it("regenerates recovery codes and shows them once", async () => {
    const regenerate = recordRoute("post", "/api/me/mfa/recovery-codes", 200, {
      recoveryCodes: CODES,
    });
    server.use(...baseHandlers({ enabled: true, recoveryCodesRemaining: 2 }), regenerate.handler);
    const { user } = renderRoute(URL_);
    expect(await screen.findByTestId("mfa-enabled")).toHaveTextContent("2 recovery codes left");
    await user.click(screen.getByTestId("mfa-regenerate-open"));
    await user.type(screen.getByLabelText("Authenticator code"), "654321");
    await user.click(screen.getByRole("button", { name: "Get new codes" }));
    expect(await screen.findByTestId("recovery-codes-dialog")).toBeVisible();
    expect(regenerate.bodies).toEqual([{ code: "654321" }]);
  });

  it("turns MFA off with password and code", async () => {
    const disable = recordRoute("post", "/api/me/mfa/disable", 204, null);
    server.use(...baseHandlers({ enabled: true, recoveryCodesRemaining: 10 }), disable.handler);
    const { user } = renderRoute(URL_);
    await user.click(await screen.findByTestId("mfa-disable-open"));
    const dialog = screen.getByTestId("disable-dialog");
    await user.type(within(dialog).getByLabelText("Password"), "my password 123");
    await user.type(within(dialog).getByLabelText("Authenticator code"), "111222");
    await user.click(within(dialog).getByRole("button", { name: "Turn off" }));
    await waitFor(() => {
      expect(disable.bodies).toEqual([{ password: "my password 123", code: "111222" }]);
    });
  });

  it("explains a 409 (production connections exist)", async () => {
    server.use(
      ...baseHandlers({ enabled: true, recoveryCodesRemaining: 10 }),
      mockProblem("post", "/api/me/mfa/disable", problem(409, "conflict")),
    );
    const { user } = renderRoute(URL_);
    await user.click(await screen.findByTestId("mfa-disable-open"));
    const dialog = screen.getByTestId("disable-dialog");
    await user.type(within(dialog).getByLabelText("Password"), "my password 123");
    await user.type(within(dialog).getByLabelText("Authenticator code"), "111222");
    await user.click(within(dialog).getByRole("button", { name: "Turn off" }));
    expect(await within(dialog).findByTestId("error-summary")).toHaveTextContent(
      "linked production accounts",
    );
  });

  it("a status failure offers to try again", async () => {
    server.use(
      mockRoute("get", "/api/me/security-events", 200, EMPTY_EVENTS),
      mockProblem("get", "/api/me/mfa", problem(500, "internal_error")),
    );
    renderRoute(URL_);
    expect(await screen.findByTestId("mfa-status-error-retry")).toBeInTheDocument();
  });
});

describe("Security › sessions (T-032)", () => {
  it("signing out everywhere ends this session too, with a notice on the sign-in page", async () => {
    const revoke = recordRoute("post", "/api/me/sessions/revoke-all", 204, null);
    server.use(...baseHandlers(), revoke.handler);
    const { user, router, queryClient } = renderRoute(URL_);
    await user.click(await screen.findByTestId("revoke-all-open"));
    await user.click(screen.getByTestId("revoke-all-confirm"));
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/login");
    });
    expect(router.state.location.search).toContain("notice=revoked-all");
    expect(queryClient.getQueryCache().findAll({ queryKey: ["me"] })).toHaveLength(0);
    expect(await screen.findByText(/signed out on every device/)).toBeVisible();
  });
});

describe("Security › history (T-032)", () => {
  const event = (n: number) => ({
    id: `0193f1b2-7c4e-7a10-8000-00000000010${String(n)}`,
    occurredAt: "2026-12-09T15:04:05Z",
    eventType: "loginAttempt",
    outcome: n % 2 === 0 ? ("failure" as const) : ("success" as const),
    ipAddress: "203.0.113.7",
    userAgent: "Firefox",
  });

  it("loads more with the cursor", async () => {
    server.use(
      mockRoute("get", "/api/me/mfa", 200, { enabled: false, recoveryCodesRemaining: 0 }),
      http.get("/api/me/security-events", ({ request }) => {
        const cursor = new URL(request.url).searchParams.get("cursor");
        return HttpResponse.json(
          cursor === null
            ? { items: [event(1), event(2)], nextCursor: "c2" }
            : { items: [event(3)], nextCursor: null },
        );
      }),
    );
    const { user } = renderRoute(URL_);
    const table = await screen.findByTestId("security-events-table");
    expect(within(table).getAllByRole("row")).toHaveLength(3);
    expect(within(table).getAllByText("Login attempt")).toHaveLength(2);
    await user.click(screen.getByTestId("security-events-more"));
    await waitFor(() => {
      expect(within(table).getAllByRole("row")).toHaveLength(4);
    });
    expect(screen.queryByTestId("security-events-more")).not.toBeInTheDocument();
  });

  it("shows an empty state and an error state", async () => {
    server.use(...baseHandlers());
    renderRoute(URL_);
    expect(await screen.findByText("No security events yet.")).toBeVisible();
  });

  it("an error offers to try again", async () => {
    server.use(
      mockRoute("get", "/api/me/mfa", 200, { enabled: false, recoveryCodesRemaining: 0 }),
      mockProblem("get", "/api/me/security-events", problem(500, "internal_error")),
    );
    renderRoute(URL_);
    expect(await screen.findByTestId("security-events-boundary-error")).toBeInTheDocument();
  });

  it("labels event types readably", () => {
    expect(eventLabel("loginAttempt")).toBe("Login attempt");
    expect(eventLabel("lockoutStarted")).toBe("Lockout started");
    expect(eventLabel("logout")).toBe("Logout");
  });
});

describe("Security › demo user (notDemo)", () => {
  it("shows every action disabled, with the explanation", async () => {
    server.use(...baseHandlers({ enabled: true, recoveryCodesRemaining: 10 }));
    renderRoute(URL_, { me: fixtureMe({ isDemo: true }) });
    await screen.findByTestId("mfa-enabled");
    expect(screen.getAllByText(DEMO_RESTRICTED_NOTICE)).toHaveLength(4);
    expect(screen.getByRole("button", { name: "Change password" })).toBeDisabled();
    expect(screen.getByLabelText("Current password")).toBeDisabled();
    expect(screen.getByTestId("mfa-regenerate-open")).toBeDisabled();
    expect(screen.getByTestId("mfa-disable-open")).toBeDisabled();
    expect(screen.getByTestId("revoke-all-open")).toBeDisabled();
    expect(screen.getByTestId("delete-account-open")).toBeDisabled();
  });

  it("the set-up button is disabled for the demo user when MFA is off", async () => {
    server.use(...baseHandlers());
    renderRoute(URL_, { me: fixtureMe({ isDemo: true }) });
    expect(await screen.findByTestId("mfa-start")).toBeDisabled();
  });
});
