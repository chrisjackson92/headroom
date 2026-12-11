import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";

import { FormErrorSummary } from "./form-error-summary";
import { TextField } from "./text-field";

describe("FormErrorSummary (BLU-006 §7 rule 3)", () => {
  it("renders nothing without errors", () => {
    render(<FormErrorSummary items={[]} />);
    expect(screen.queryByTestId("error-summary")).not.toBeInTheDocument();
  });

  it("is an alert, takes focus and lists the problems", () => {
    render(
      <FormErrorSummary
        items={[
          { field: "email", message: "Enter your email address" },
          { message: "Something else went wrong" },
        ]}
      />,
    );
    const summary = screen.getByRole("alert");
    expect(summary).toHaveFocus();
    expect(screen.getByRole("heading", { level: 2, name: "There is a problem" })).toBeVisible();
    expect(screen.getByTestId("error-summary-general")).toHaveTextContent("Something else");
  });

  it("each field link moves focus to its input", async () => {
    const user = userEvent.setup();
    render(
      <>
        <FormErrorSummary items={[{ field: "email", message: "Enter your email address" }]} />
        <TextField name="email" label="Email address" error="Enter your email address" />
      </>,
    );
    await user.click(screen.getByRole("link", { name: "Enter your email address" }));
    expect(screen.getByLabelText("Email address")).toHaveFocus();
  });

  it("re-focuses on every failed attempt", () => {
    const items = [{ message: "Bad" }];
    const { rerender } = render(<FormErrorSummary items={items} attempt={1} />);
    screen.getByRole("alert").blur();
    expect(screen.getByRole("alert")).not.toHaveFocus();
    rerender(<FormErrorSummary items={items} attempt={2} />);
    expect(screen.getByRole("alert")).toHaveFocus();
  });
});
