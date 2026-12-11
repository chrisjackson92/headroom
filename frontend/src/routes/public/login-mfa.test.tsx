import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { mockProblem, problem, recordRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

import { WRONG_CODE_MESSAGE } from "./login-mfa";

const SIGNED_IN = { status: "signedIn", user: fixtureMe({ mfaEnabled: true }) } as const;

describe("Login MFA step (T-029)", () => {
  it("asks for the code with the right autocomplete and keyboard", async () => {
    renderRoute("/login/mfa", { me: null });
    const input = await screen.findByLabelText("Authenticator code");
    expect(input).toHaveAttribute("autocomplete", "one-time-code");
    expect(input).toHaveAttribute("inputmode", "numeric");
  });

  it("sends only `code` (spaces removed) and goes to returnTo", async () => {
    const mfa = recordRoute("post", "/api/auth/login/mfa", 200, SIGNED_IN);
    server.use(mfa.handler);
    const { user, router } = renderRoute("/login/mfa?returnTo=%2Fbudget%2F2026-12", { me: null });
    await user.type(await screen.findByLabelText("Authenticator code"), "123 456");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/budget/2026-12");
    });
    expect(mfa.bodies).toEqual([{ code: "123456" }]);
  });

  it("toggles to a recovery code and sends only `recoveryCode`", async () => {
    const mfa = recordRoute("post", "/api/auth/login/mfa", 200, SIGNED_IN);
    server.use(mfa.handler);
    const { user } = renderRoute("/login/mfa", { me: null });
    await user.click(await screen.findByRole("button", { name: "Use a recovery code instead" }));
    const field = screen.getByLabelText("Recovery code");
    expect(field).toHaveAttribute("autocomplete", "off");
    await user.type(field, " abcde-12345 ");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    await waitFor(() => {
      expect(mfa.bodies).toEqual([{ recoveryCode: "abcde-12345" }]);
    });
    expect(screen.queryByLabelText("Authenticator code")).not.toBeInTheDocument();
  });

  it("can switch back to the authenticator code", async () => {
    const { user } = renderRoute("/login/mfa", { me: null });
    await user.click(await screen.findByRole("button", { name: "Use a recovery code instead" }));
    await user.click(screen.getByRole("button", { name: "Use an authenticator code instead" }));
    expect(screen.getByLabelText("Authenticator code")).toBeInTheDocument();
  });

  it("validates a malformed code before calling the API", async () => {
    const { user } = renderRoute("/login/mfa", { me: null });
    await user.type(await screen.findByLabelText("Authenticator code"), "12");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent(
      "The code must be 6 digits",
    );
  });

  it("wrong code: explains the 5-minute window and links back to sign in", async () => {
    server.use(mockProblem("post", "/api/auth/login/mfa", problem(401, "invalid_credentials")));
    const { user } = renderRoute("/login/mfa", { me: null });
    await user.type(await screen.findByLabelText("Authenticator code"), "000000");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent(WRONG_CODE_MESSAGE);
    expect(screen.getByTestId("mfa-back")).toHaveAttribute("href", "/login");
  });

  it("429 shows the server's retry window and disables the button", async () => {
    server.use(
      mockProblem("post", "/api/auth/login/mfa", problem(429, "rate_limited"), {
        "Retry-After": "120",
      }),
    );
    const { user } = renderRoute("/login/mfa", { me: null });
    await user.type(await screen.findByLabelText("Authenticator code"), "000000");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent("Try again in 2 minutes.");
    expect(screen.getByRole("button", { name: "Continue" })).toBeDisabled();
  });

  it("an unsafe returnTo is not followed by the back link", async () => {
    renderRoute("/login/mfa?returnTo=https%3A%2F%2Fevil.example", { me: null });
    expect(await screen.findByTestId("mfa-back")).toHaveAttribute(
      "href",
      "/login?returnTo=%2Fdashboard",
    );
  });
});
