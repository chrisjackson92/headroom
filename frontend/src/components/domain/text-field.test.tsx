import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";

import { PasswordField } from "./password-field";
import { TextField } from "./text-field";

describe("TextField (BLU-006 §7)", () => {
  it("has a visible label above the input, linked by id", () => {
    render(<TextField name="email" label="Email address" />);
    const input = screen.getByLabelText("Email address");
    expect(input).toHaveAttribute("id", "field-email");
    expect(input).not.toHaveAttribute("aria-invalid");
    expect(input).not.toHaveAttribute("aria-describedby");
  });

  it("links the hint and the inline error and marks the input invalid", () => {
    render(
      <TextField name="email" label="Email address" hint="We never share it." error="Enter it." />,
    );
    const input = screen.getByLabelText("Email address");
    expect(input).toHaveAttribute("aria-invalid", "true");
    expect(input).toHaveAccessibleDescription("We never share it. Error: Enter it.");
    expect(screen.getByTestId("email-error")).toHaveTextContent("Error: Enter it.");
  });

  it("marks optional fields instead of asterisking required ones", () => {
    render(<TextField name="note" label="Note" optional />);
    expect(screen.getByText("(optional)")).toBeInTheDocument();
    expect(screen.queryByText("*")).not.toBeInTheDocument();
  });

  it("passes input props through (autocomplete, type)", () => {
    render(<TextField name="email" label="Email" type="email" autoComplete="username" />);
    expect(screen.getByLabelText("Email")).toHaveAttribute("autocomplete", "username");
    expect(screen.getByLabelText("Email")).toHaveAttribute("type", "email");
  });
});

describe("PasswordField (BLU-006 §7 rule 8)", () => {
  it("toggles visibility with a labelled button and allows paste", async () => {
    const user = userEvent.setup();
    render(<PasswordField name="password" label="Password" autoComplete="current-password" />);
    const input = screen.getByLabelText("Password");
    expect(input).toHaveAttribute("type", "password");
    expect(input).not.toHaveAttribute("onpaste");
    expect(input).toHaveAttribute("autocomplete", "current-password");

    await user.click(screen.getByRole("button", { name: "Show password" }));
    expect(input).toHaveAttribute("type", "text");
    await user.click(screen.getByRole("button", { name: "Hide password" }));
    expect(input).toHaveAttribute("type", "password");
  });

  it("pasting works", async () => {
    const user = userEvent.setup();
    render(<PasswordField name="password" label="Password" />);
    await user.click(screen.getByLabelText("Password"));
    await user.paste("correct horse battery staple");
    expect(screen.getByLabelText("Password")).toHaveValue("correct horse battery staple");
  });
});
