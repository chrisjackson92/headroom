import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { mockProblem, problem, recordRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";

import { FORGOT_CONFIRMATION } from "./forgot-password";

describe("Forgot password (T-030)", () => {
  it("always shows the same confirmation, whatever the address", async () => {
    const forgot = recordRoute("post", "/api/auth/forgot-password", 202, { message: "ok" });
    server.use(forgot.handler);
    const { user } = renderRoute("/forgot-password", { me: null });
    await user.type(await screen.findByLabelText("Email address"), "nobody@example.com");
    await user.click(screen.getByRole("button", { name: "Send reset link" }));
    const heading = await screen.findByRole("heading", { level: 1, name: "Check your email" });
    expect(heading).toHaveFocus();
    expect(screen.getByTestId("page-description")).toHaveTextContent(FORGOT_CONFIRMATION);
    expect(FORGOT_CONFIRMATION).not.toMatch(/no account|not found|doesn’t exist/i);
    expect(forgot.bodies).toEqual([{ email: "nobody@example.com" }]);
  });

  it("validates the address first", async () => {
    const { user } = renderRoute("/forgot-password", { me: null });
    await user.type(await screen.findByLabelText("Email address"), "nope");
    await user.click(screen.getByRole("button", { name: "Send reset link" }));
    expect(await screen.findByTestId("error-summary")).toHaveFocus();
    expect(document.title).toBe("Error: Reset your password · Headroom");
  });

  it("429 shows the server's window and keeps the form", async () => {
    server.use(
      mockProblem("post", "/api/auth/forgot-password", problem(429, "rate_limited"), {
        "Retry-After": "60",
      }),
    );
    const { user } = renderRoute("/forgot-password", { me: null });
    await user.type(await screen.findByLabelText("Email address"), "ada@example.com");
    await user.click(screen.getByRole("button", { name: "Send reset link" }));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent("Try again in 1 minute.");
    expect(screen.getByTestId("forgot-form")).toBeInTheDocument();
  });
});

describe("Reset password (T-030)", () => {
  const LINK = "/reset-password?email=ada%40example.com&token=tok%2B1";

  it("sends email, token and new password, then goes to sign in with an announced message", async () => {
    const reset = recordRoute("post", "/api/auth/reset-password", 204, null);
    server.use(reset.handler);
    const { user, router } = renderRoute(LINK, { me: null });
    await user.type(await screen.findByLabelText("New password"), "a brand new passphrase");
    await user.click(screen.getByRole("button", { name: "Save new password" }));
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/login");
    });
    expect(reset.bodies).toEqual([
      { email: "ada@example.com", token: "tok+1", newPassword: "a brand new passphrase" },
    ]);
    expect(
      await screen.findByText("Your password has been changed. Sign in with your new password."),
    ).toBeVisible();
    expect(screen.getByTestId("login-notice")).toHaveAttribute("role", "status");
  });

  it("invalid_token: asks for a new link", async () => {
    server.use(mockProblem("post", "/api/auth/reset-password", problem(400, "invalid_token")));
    const { user } = renderRoute(LINK, { me: null });
    await user.type(await screen.findByLabelText("New password"), "a brand new passphrase");
    await user.click(screen.getByRole("button", { name: "Save new password" }));
    expect(await screen.findByTestId("reset-invalid")).toHaveTextContent(
      "expired or was already used",
    );
    expect(screen.getByRole("link", { name: "Request a new link" })).toHaveAttribute(
      "href",
      "/forgot-password",
    );
  });

  it("422 (breached or short): summary focused with an inline error", async () => {
    server.use(
      mockProblem(
        "post",
        "/api/auth/reset-password",
        problem(422, "validation_failed", {
          errors: { newPassword: ["This password has appeared in a data breach."] },
        }),
      ),
    );
    const { user } = renderRoute(LINK, { me: null });
    await user.type(await screen.findByLabelText("New password"), "a brand new passphrase");
    await user.click(screen.getByRole("button", { name: "Save new password" }));
    expect(await screen.findByTestId("error-summary")).toHaveFocus();
    expect(screen.getByTestId("newPassword-error")).toHaveTextContent("data breach");
  });

  it("a link without email or token reads as expired", async () => {
    renderRoute("/reset-password", { me: null });
    expect(await screen.findByTestId("reset-invalid")).toBeInTheDocument();
  });
});
