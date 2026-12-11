import { screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it } from "vitest";

import { resetFailedLogins } from "@/lib/auth/failed-logins";
import { mockProblem, mockRoute, problem, recordRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

import {
  BAD_CREDENTIALS_MESSAGE,
  describeLoginFailure,
  LOCKOUT_HINT,
  UNCONFIRMED_MESSAGE,
} from "./login";
import { toApiError } from "@/lib/api/problem";

beforeEach(() => {
  resetFailedLogins();
});
afterEach(() => {
  resetFailedLogins();
});

async function fillAndSubmit(
  user: ReturnType<typeof renderRoute>["user"],
  email = "ada@example.com",
  password = "correct horse battery",
) {
  await user.type(await screen.findByLabelText("Email address"), email);
  await user.type(screen.getByLabelText("Password"), password);
  await user.click(screen.getByRole("button", { name: "Sign in" }));
}

describe("Login (T-029)", () => {
  it("has correct autocomplete attributes (username, current-password)", async () => {
    renderRoute("/login", { me: null });
    expect(await screen.findByLabelText("Email address")).toHaveAttribute(
      "autocomplete",
      "username",
    );
    expect(screen.getByLabelText("Password")).toHaveAttribute("autocomplete", "current-password");
  });

  it("validates on submit: error summary is focused, title is prefixed, fields are linked", async () => {
    const { user } = renderRoute("/login", { me: null });
    await user.click(await screen.findByRole("button", { name: "Sign in" }));
    const summary = await screen.findByTestId("error-summary");
    expect(summary).toHaveFocus();
    expect(summary).toHaveTextContent("Enter your email address");
    expect(summary).toHaveTextContent("Enter your password");
    expect(document.title).toBe("Error: Sign in · Headroom");
    expect(screen.getByLabelText("Email address")).toHaveAttribute("aria-invalid", "true");
    await user.click(screen.getByTestId("error-summary-link-email"));
    expect(screen.getByLabelText("Email address")).toHaveFocus();
  });

  it("signs in and goes to returnTo", async () => {
    const login = recordRoute("post", "/api/auth/login", 200, {
      status: "signedIn",
      user: fixtureMe(),
    });
    server.use(login.handler);
    const { user, router } = renderRoute("/login?returnTo=%2Fgoals", { me: null });
    server.use(mockRoute("get", "/api/auth/csrf", 204, null));
    await fillAndSubmit(user);
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/goals");
    });
    expect(login.bodies).toEqual([{ email: "ada@example.com", password: "correct horse battery" }]);
  });

  it.each([
    "https://evil.example/steal",
    "//evil.example",
    "/\\evil.example",
    "javascript:alert(1)",
  ])("ignores an unsafe returnTo (%s) and goes to the dashboard", async (unsafe) => {
    server.use(
      mockRoute("post", "/api/auth/login", 200, { status: "signedIn", user: fixtureMe() }),
    );
    const { user, router } = renderRoute(`/login?returnTo=${encodeURIComponent(unsafe)}`, {
      me: null,
    });
    server.use(mockRoute("get", "/api/auth/csrf", 204, null));
    await fillAndSubmit(user);
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/dashboard");
    });
    expect(router.state.location.search).toBe("");
  });

  it("an already signed-in visitor is sent on to returnTo", async () => {
    const { router } = renderRoute("/login?returnTo=%2Frecurring", { me: fixtureMe() });
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/recurring");
    });
  });

  it("goes to the MFA step carrying returnTo when a second step is needed", async () => {
    server.use(mockRoute("post", "/api/auth/login", 200, { status: "mfaRequired", user: null }));
    const { user, router } = renderRoute("/login?returnTo=%2Fgoals", { me: null });
    await fillAndSubmit(user);
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/login/mfa");
    });
    expect(router.state.location.search).toBe("?returnTo=%2Fgoals");
  });

  it("wrong credentials: generic message, never says which part was wrong", async () => {
    server.use(mockProblem("post", "/api/auth/login", problem(401, "invalid_credentials")));
    const { user } = renderRoute("/login", { me: null });
    await fillAndSubmit(user);
    expect(await screen.findByTestId("error-summary")).toHaveTextContent(BAD_CREDENTIALS_MESSAGE);
    expect(screen.queryByTestId("lockout-hint")).not.toBeInTheDocument();
  });

  it("shows the generic lockout hint after three failures in this tab", async () => {
    server.use(mockProblem("post", "/api/auth/login", problem(401, "invalid_credentials")));
    const { user } = renderRoute("/login", { me: null });
    await fillAndSubmit(user);
    await screen.findByTestId("error-summary");
    await user.click(screen.getByRole("button", { name: "Sign in" }));
    await waitFor(() => {
      expect(screen.queryByTestId("lockout-hint")).not.toBeInTheDocument();
    });
    await user.click(screen.getByRole("button", { name: "Sign in" }));
    expect(await screen.findByTestId("lockout-hint")).toHaveTextContent(LOCKOUT_HINT);
    expect(screen.getByRole("link", { name: "Reset your password" })).toHaveAttribute(
      "href",
      "/forgot-password",
    );
  });

  it("unconfirmed email: explains and offers a new link", async () => {
    const resend = recordRoute("post", "/api/auth/resend-confirmation", 202, { message: "ok" });
    server.use(
      mockProblem("post", "/api/auth/login", problem(403, "email_unconfirmed")),
      resend.handler,
    );
    const { user } = renderRoute("/login", { me: null });
    await fillAndSubmit(user);
    expect(await screen.findByTestId("error-summary")).toHaveTextContent(UNCONFIRMED_MESSAGE);
    await user.click(await screen.findByRole("button", { name: "Send a new link" }));
    await waitFor(() => {
      expect(resend.bodies).toEqual([{ email: "ada@example.com" }]);
    });
  });

  it("429: shows the server's retry window (not a hard-coded one) and disables the button", async () => {
    server.use(
      mockProblem("post", "/api/auth/login", problem(429, "rate_limited"), {
        "Retry-After": "300",
      }),
    );
    const { user } = renderRoute("/login", { me: null });
    await fillAndSubmit(user);
    expect(await screen.findByTestId("error-summary")).toHaveTextContent("Try again in 5 minutes.");
    expect(screen.getByRole("button", { name: "Sign in" })).toBeDisabled();
  });

  it("a different Retry-After gives a different window", async () => {
    server.use(
      mockProblem("post", "/api/auth/login", problem(429, "rate_limited"), {
        "Retry-After": "45",
      }),
    );
    const { user } = renderRoute("/login", { me: null });
    await fillAndSubmit(user);
    expect(await screen.findByTestId("error-summary")).toHaveTextContent(
      "Try again in 45 seconds.",
    );
  });

  it.each([
    ["session-ended", "Your session ended."],
    ["idle", "inactive"],
    ["signed-out", "You’ve signed out."],
    ["revoked-all", "every device"],
    ["password-reset", "Your password has been changed."],
  ])("announces the %s notice in a status region", async (notice, text) => {
    renderRoute(`/login?notice=${notice}`, { me: null });
    expect(await screen.findByText(new RegExp(text))).toBeVisible();
    expect(screen.getByTestId("login-notice")).toHaveAttribute("role", "status");
  });

  it("ignores an unknown notice code", async () => {
    renderRoute("/login?notice=%3Cscript%3E", { me: null });
    await screen.findByRole("heading", { level: 1, name: "Sign in" });
    expect(screen.getByTestId("login-notice")).toBeEmptyDOMElement();
  });
});

describe("describeLoginFailure", () => {
  it("passes a network failure through as a generic action error", () => {
    expect(describeLoginFailure(new TypeError("Failed to fetch"), "a@b.c").message).toMatch(
      /Something went wrong/,
    );
  });

  it("only counts invalid credentials toward the hint", () => {
    const rateLimited = toApiError(429, problem(429, "rate_limited"));
    expect(describeLoginFailure(rateLimited, "a@b.c").showHint).toBe(false);
  });
});
