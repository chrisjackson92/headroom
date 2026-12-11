import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { EmptyState } from "./empty-state";

describe("EmptyState (BLU-006 §5, §6)", () => {
  it("explains why and offers one action", () => {
    render(
      <EmptyState
        title="No transactions yet"
        description="Link an account to import them automatically."
        action={<button type="button">Link account</button>}
      />,
    );
    expect(screen.getByText("No transactions yet")).toBeInTheDocument();
    expect(screen.getByText("Link an account to import them automatically.")).toBeInTheDocument();
    expect(screen.getAllByRole("button")).toHaveLength(1);
  });

  it("renders with a title only", () => {
    render(<EmptyState title="No goals yet" data-testid="goals-empty" />);
    expect(screen.getByTestId("goals-empty")).toHaveTextContent("No goals yet");
    expect(screen.queryByRole("button")).not.toBeInTheDocument();
  });
});
