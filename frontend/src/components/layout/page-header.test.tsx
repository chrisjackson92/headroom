import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { documentTitle, PageHeader } from "./page-header";

describe("PageHeader", () => {
  it("renders one focusable-by-script <h1>, description and actions", () => {
    render(
      <PageHeader
        title="Goals"
        description="Savings goals and spending limits."
        actions={<button type="button">New goal</button>}
      />,
    );
    const heading = screen.getByRole("heading", { level: 1, name: "Goals" });
    expect(heading).toHaveAttribute("tabindex", "-1");
    expect(screen.getByTestId("page-description")).toHaveTextContent(
      "Savings goals and spending limits.",
    );
    expect(screen.getByRole("button", { name: "New goal" })).toBeInTheDocument();
    expect(document.title).toBe("Goals · Headroom");
  });

  it("prefixes the document title with 'Error: ' when the page shows form errors (BLU-006 §7)", () => {
    render(<PageHeader title="Sign in" hasError />);
    expect(document.title).toBe("Error: Sign in · Headroom");
    expect(documentTitle("Headroom", true)).toBe("Error: Headroom");
  });

  it("omits optional parts", () => {
    render(<PageHeader title="Reports" />);
    expect(screen.queryByTestId("page-description")).not.toBeInTheDocument();
    expect(screen.queryByTestId("page-actions")).not.toBeInTheDocument();
  });

  it("documentTitle keeps the landing page as just the app name", () => {
    expect(documentTitle("Headroom")).toBe("Headroom");
    expect(documentTitle("Budget")).toBe("Budget · Headroom");
  });
});
