import { screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { renderRoute } from "@/test/render";

import { DEMO_SOON_MESSAGE } from "./landing";

describe("Landing (T-034)", () => {
  it("has one h1 and the ways in for visitors", async () => {
    renderRoute("/", { me: null });
    expect(await screen.findByRole("heading", { level: 1, name: "Headroom" })).toBeVisible();
    expect(screen.getAllByRole("heading", { level: 1 })).toHaveLength(1);
    expect(screen.getByTestId("landing-register")).toHaveAttribute("href", "/register");
    expect(screen.getByTestId("landing-login")).toHaveAttribute("href", "/login");
    expect(screen.getByTestId("landing-screenshots")).toBeVisible();
  });

  it("the demo button explains it is not open yet", async () => {
    const { user } = renderRoute("/", { me: null });
    await user.click(await screen.findByTestId("landing-demo"));
    expect(screen.getByTestId("landing-demo-notice")).toHaveTextContent(DEMO_SOON_MESSAGE);
  });

  it("signed-in visitors get a dashboard link instead", async () => {
    renderRoute("/");
    expect(await screen.findByTestId("landing-dashboard")).toHaveAttribute("href", "/dashboard");
    expect(screen.queryByTestId("landing-demo")).not.toBeInTheDocument();
  });
});

describe("Privacy policy (T-034)", () => {
  it("covers IP logging, retention, deletion and Plaid, one h1", async () => {
    renderRoute("/privacy", { me: null });
    expect(await screen.findByRole("heading", { level: 1, name: "Privacy policy" })).toBeVisible();
    for (const name of [
      "IP addresses and security history",
      "How long we keep it",
      "Deleting your data",
      "Linked bank accounts (Plaid)",
    ]) {
      expect(screen.getByRole("heading", { level: 2, name })).toBeVisible();
    }
    expect(screen.getAllByRole("heading", { level: 1 })).toHaveLength(1);
  });
});
