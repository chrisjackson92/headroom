import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { mockProblem, problem, recordRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";

const USER_ID = "0193f1b2-7c4e-7a10-8000-0000000000aa";

describe("Confirm email (T-028)", () => {
  it("confirms once with the link's userId and token and offers sign in", async () => {
    const confirm = recordRoute("post", "/api/auth/confirm-email", 204, null);
    server.use(confirm.handler);
    renderRoute(`/confirm-email?userId=${USER_ID}&token=abc%2F123`, { me: null });
    expect(await screen.findByTestId("confirm-success")).toBeInTheDocument();
    expect(await screen.findByText(/Your email address is confirmed/)).toBeVisible();
    expect(screen.getByRole("link", { name: "Sign in" })).toHaveAttribute("href", "/login");
    expect(confirm.bodies).toEqual([{ userId: USER_ID, token: "abc/123" }]);
  });

  it("expired or used link: says so and lets the user ask for a new one", async () => {
    server.use(mockProblem("post", "/api/auth/confirm-email", problem(400, "invalid_token")));
    const resend = recordRoute("post", "/api/auth/resend-confirmation", 202, { message: "ok" });
    server.use(resend.handler);
    const { user } = renderRoute(`/confirm-email?userId=${USER_ID}&token=old`, { me: null });
    expect(await screen.findByTestId("confirm-invalid")).toHaveTextContent(
      "expired or was already used",
    );
    await user.click(screen.getByRole("button", { name: "Send a new link" }));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent(
      "Enter your email address",
    );
    await user.type(screen.getByLabelText("Email address"), "ada@example.com");
    await user.click(screen.getByRole("button", { name: "Send a new link" }));
    await waitFor(() => {
      expect(resend.bodies).toEqual([{ email: "ada@example.com" }]);
    });
    expect(await screen.findByText(/we’ve sent a new link/)).toBeVisible();
  });

  it("a link with missing parameters reads the same", async () => {
    renderRoute("/confirm-email", { me: null });
    expect(await screen.findByTestId("confirm-invalid")).toBeInTheDocument();
  });

  it("a server failure offers to try again", async () => {
    server.use(mockProblem("post", "/api/auth/confirm-email", problem(500, "internal_error")));
    const { user } = renderRoute(`/confirm-email?userId=${USER_ID}&token=t`, { me: null });
    const retry = await screen.findByTestId("confirm-error-retry");
    server.use(recordRoute("post", "/api/auth/confirm-email", 204, null).handler);
    await user.click(retry);
    expect(await screen.findByTestId("confirm-success")).toBeInTheDocument();
  });
});
