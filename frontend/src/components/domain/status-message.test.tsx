import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { StatusMessage } from "./status-message";

describe("StatusMessage", () => {
  it("renders the live region first, then the text (so it is announced)", async () => {
    render(<StatusMessage message="Your password has been changed." />);
    const region = screen.getByRole("status");
    expect(region).toBeEmptyDOMElement();
    expect(await screen.findByText("Your password has been changed.")).toBeVisible();
    expect(region).toHaveTextContent("Your password has been changed.");
  });

  it("clears when the message goes away", async () => {
    const { rerender } = render(<StatusMessage message="Saved" />);
    await screen.findByText("Saved");
    rerender(<StatusMessage message={null} />);
    await Promise.resolve();
    await new Promise((resolve) => setTimeout(resolve, 150));
    expect(screen.queryByText("Saved")).not.toBeInTheDocument();
  });
});
