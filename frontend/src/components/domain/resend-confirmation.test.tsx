import { screen } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { describe, expect, it } from "vitest";

import { mockProblem, problem } from "@/test/msw-typed";
import { renderWithProviders } from "@/test/render";
import { server } from "@/test/server";

import { RESEND_CONFIRMED_MESSAGE, ResendConfirmation } from "./resend-confirmation";

describe("ResendConfirmation (T-028)", () => {
  it("sends the address and announces the same message whatever the account state", async () => {
    let body: unknown;
    server.use(
      http.post("/api/auth/resend-confirmation", async ({ request }) => {
        body = await request.json();
        return HttpResponse.json({ message: "Sent" }, { status: 202 });
      }),
    );
    const { user } = renderWithProviders(<ResendConfirmation email="ada@example.com" />);
    await user.click(screen.getByRole("button", { name: "Send a new link" }));
    expect(await screen.findByText(RESEND_CONFIRMED_MESSAGE)).toBeVisible();
    expect(screen.getByRole("status")).toHaveTextContent("If that address needs confirming");
    expect(body).toEqual({ email: "ada@example.com" });
  });

  it("shows the server's retry window on 429", async () => {
    server.use(
      mockProblem("post", "/api/auth/resend-confirmation", problem(429, "rate_limited"), {
        "Retry-After": "60",
      }),
    );
    const { user } = renderWithProviders(<ResendConfirmation email="ada@example.com" />);
    await user.click(screen.getByRole("button", { name: "Send a new link" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Try again in 1 minute.");
  });
});
