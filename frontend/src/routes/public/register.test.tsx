import { screen, waitFor } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { mockProblem, problem, recordRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

const ACCEPTED = { message: "If this address can be used, we’ve sent an email." };

async function fill(
  user: ReturnType<typeof renderRoute>["user"],
  password = "correct horse battery",
) {
  await user.type(await screen.findByLabelText("Your name"), "Ada Lovelace");
  await user.type(screen.getByLabelText("Email address"), "ada@example.com");
  await user.type(screen.getByLabelText("Password"), password);
}

describe("Register (T-028)", () => {
  it("shows the password hint before typing and uses new-password autocomplete", async () => {
    renderRoute("/register", { me: null });
    const password = await screen.findByLabelText("Password");
    expect(password).toHaveAttribute("autocomplete", "new-password");
    expect(password).toHaveAccessibleDescription(/at least 12 characters/i);
    expect(screen.getByLabelText("Time zone")).toHaveValue(
      Intl.DateTimeFormat().resolvedOptions().timeZone,
    );
  });

  it("sends the form and shows the same check-your-email page, focused", async () => {
    const register = recordRoute("post", "/api/auth/register", 202, ACCEPTED);
    server.use(register.handler);
    const { user } = renderRoute("/register", { me: null });
    await fill(user);
    await user.click(screen.getByRole("button", { name: "Create account" }));
    const heading = await screen.findByRole("heading", { level: 1, name: "Check your email" });
    await waitFor(() => {
      expect(heading).toHaveFocus();
    });
    expect(register.bodies[0]).toMatchObject({
      email: "ada@example.com",
      displayName: "Ada Lovelace",
      password: "correct horse battery",
    });
    const copy = screen.getByTestId("check-your-email").textContent;
    expect(copy).toContain("ada@example.com");
    // Never reveals whether the address is already registered.
    expect(copy).not.toMatch(/already|exists|registered|taken|created/i);
  });

  it("can ask for a new link from the check-your-email page", async () => {
    const resend = recordRoute("post", "/api/auth/resend-confirmation", 202, ACCEPTED);
    server.use(recordRoute("post", "/api/auth/register", 202, ACCEPTED).handler, resend.handler);
    const { user } = renderRoute("/register", { me: null });
    await fill(user);
    await user.click(screen.getByRole("button", { name: "Create account" }));
    await user.click(await screen.findByRole("button", { name: "Send a new link" }));
    await waitFor(() => {
      expect(resend.bodies).toEqual([{ email: "ada@example.com" }]);
    });
  });

  it("client validation: summary focused, inline errors, nothing sent", async () => {
    const register = recordRoute("post", "/api/auth/register", 202, ACCEPTED);
    server.use(register.handler);
    const { user } = renderRoute("/register", { me: null });
    await fill(user, "short");
    await user.click(screen.getByRole("button", { name: "Create account" }));
    const summary = await screen.findByTestId("error-summary");
    expect(summary).toHaveFocus();
    expect(summary).toHaveTextContent("Password must be at least 12 characters");
    expect(screen.getByTestId("password-error")).toHaveTextContent("at least 12 characters");
    expect(register.bodies).toHaveLength(0);
  });

  it("server 422 (breached password) → error summary focused + inline error", async () => {
    server.use(
      mockProblem(
        "post",
        "/api/auth/register",
        problem(422, "validation_failed", {
          errors: {
            password: ["This password has appeared in a data breach. Choose a different one."],
          },
        }),
      ),
    );
    const { user } = renderRoute("/register", { me: null });
    await fill(user);
    await user.click(screen.getByRole("button", { name: "Create account" }));
    const summary = await screen.findByTestId("error-summary");
    expect(summary).toHaveFocus();
    expect(summary).toHaveTextContent("appeared in a data breach");
    expect(screen.getByTestId("password-error")).toHaveTextContent("appeared in a data breach");
    expect(document.title).toBe("Error: Create your account · Headroom");
    await user.click(screen.getByTestId("error-summary-link-password"));
    expect(screen.getByLabelText("Password")).toHaveFocus();
  });

  it("a 422 on an unknown field is not lost: it appears in the summary", async () => {
    server.use(
      mockProblem(
        "post",
        "/api/auth/register",
        problem(422, "validation_failed", { errors: { somethingNew: ["Not allowed."] } }),
      ),
    );
    const { user } = renderRoute("/register", { me: null });
    await fill(user);
    await user.click(screen.getByRole("button", { name: "Create account" }));
    expect(await screen.findByTestId("error-summary-general")).toHaveTextContent("Not allowed.");
  });

  it("429 shows the server's window", async () => {
    server.use(
      mockProblem("post", "/api/auth/register", problem(429, "rate_limited"), {
        "Retry-After": "30",
      }),
    );
    const { user } = renderRoute("/register", { me: null });
    await fill(user);
    await user.click(screen.getByRole("button", { name: "Create account" }));
    expect(await screen.findByTestId("error-summary")).toHaveTextContent(
      "Try again in 30 seconds.",
    );
  });

  it("sends a signed-in visitor to the dashboard", async () => {
    const { router } = renderRoute("/register", { me: fixtureMe() });
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/dashboard");
    });
  });
});
