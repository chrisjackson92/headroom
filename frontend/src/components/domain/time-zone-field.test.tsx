import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { TimeZoneField } from "./time-zone-field";

describe("TimeZoneField (T-031)", () => {
  it("is a labelled, searchable input backed by a datalist of IANA zones", () => {
    const { container } = render(<TimeZoneField name="timeZone" />);
    const input = screen.getByLabelText("Time zone");
    const listId = input.getAttribute("list");
    expect(listId).toBe("timeZone-options");
    const options = [...container.querySelectorAll(`datalist#${String(listId)} option`)].map(
      (option) => option.getAttribute("value"),
    );
    expect(options).toContain("America/New_York");
    expect(options).toContain("Europe/London");
    expect(input).toHaveAccessibleDescription(/Start typing to search/);
  });

  it("offers exactly the zones it is given", () => {
    const { container } = render(<TimeZoneField name="timeZone" zones={["Asia/Tokyo"]} />);
    expect(container.querySelectorAll("datalist option")).toHaveLength(1);
  });

  it("shows an inline error", () => {
    render(<TimeZoneField name="timeZone" error="Choose a time zone from the list" />);
    expect(screen.getByLabelText("Time zone")).toHaveAttribute("aria-invalid", "true");
  });
});
