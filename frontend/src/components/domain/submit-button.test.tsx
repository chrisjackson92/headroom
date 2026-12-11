import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { SubmitButton } from "./submit-button";

describe("SubmitButton", () => {
  it("is a submit button with its label", () => {
    render(<SubmitButton>Sign in</SubmitButton>);
    const button = screen.getByRole("button", { name: "Sign in" });
    expect(button).toHaveAttribute("type", "submit");
    expect(button).toBeEnabled();
    expect(button).toHaveAttribute("aria-busy", "false");
  });

  it("while pending: disabled, busy, and says what is happening", () => {
    render(
      <SubmitButton pending pendingLabel="Signing in…">
        Sign in
      </SubmitButton>,
    );
    const button = screen.getByRole("button", { name: "Signing in…" });
    expect(button).toBeDisabled();
    expect(button).toHaveAttribute("aria-busy", "true");
  });

  it("keeps the label when pending without a pending label; honours disabled", () => {
    const { rerender } = render(<SubmitButton pending>Save</SubmitButton>);
    expect(screen.getByRole("button", { name: "Save" })).toBeDisabled();
    rerender(<SubmitButton disabled>Save</SubmitButton>);
    expect(screen.getByRole("button", { name: "Save" })).toBeDisabled();
  });
});
