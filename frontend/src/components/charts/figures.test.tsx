import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { HeroFigure } from "./hero-figure";
import { Meter } from "./meter";
import { MeterList } from "./meter-list";
import { StatTile } from "./stat-tile";

describe("Meter and MeterList (BLU-004 §7.3)", () => {
  it("shows the used amount against its own limit and exposes it as a meter", () => {
    render(<Meter label="Dining" value={412} max={500} />);
    const meter = screen.getByRole("meter", { name: "Dining" });
    expect(meter).toHaveAttribute("aria-valuetext", "$412.00 of $500.00");
    expect(screen.getByText("$412.00 of $500.00")).toBeInTheDocument();
    expect(screen.queryByTestId("meter-status")).not.toBeInTheDocument();
  });

  it("adds an icon and a word for warning and over, never colour alone", () => {
    const { rerender } = render(<Meter label="Dining" value={450} max={500} status="warning" />);
    expect(screen.getByTestId("meter-status")).toHaveTextContent("Near the limit");
    expect(screen.getByTestId("meter-status").querySelector("svg")).toBeInTheDocument();
    rerender(<Meter label="Dining" value={560} max={500} status="over" />);
    expect(screen.getByTestId("meter-status")).toHaveTextContent("Over");
  });

  it("caps the fill at the track and handles zero and invalid limits", () => {
    const { rerender } = render(<Meter label="A" value={900} max={500} />);
    expect(screen.getByTestId("meter-fill")).toHaveStyle({ width: "100%" });
    rerender(<Meter label="A" value={0} max={500} />);
    expect(screen.getByTestId("meter-fill")).toHaveStyle({ width: "0%" });
    rerender(<Meter label="A" value={10} max={0} />);
    expect(screen.getByTestId("meter-fill")).toHaveStyle({ width: "0%" });
  });

  it("lists meters, or nothing when empty", () => {
    const { rerender, container } = render(
      <MeterList
        label="Spending limits"
        items={[
          { id: "1", label: "Dining", value: 1, max: 2 },
          { id: "2", label: "Fun", value: 1, max: 4 },
        ]}
      />,
    );
    expect(screen.getByRole("list", { name: "Spending limits" })).toBeInTheDocument();
    expect(screen.getAllByRole("listitem")).toHaveLength(2);
    rerender(<MeterList label="Spending limits" items={[]} />);
    expect(container).toBeEmptyDOMElement();
  });
});

describe("HeroFigure", () => {
  it("shows the API figure with its label and detail", () => {
    render(<HeroFigure label="Safe to spend" amount={1840} detail="$59/day left" />);
    expect(screen.getByLabelText("Safe to spend")).toBeInTheDocument();
    expect(screen.getByTestId("hero-figure-value")).toHaveTextContent("$1,840.00");
    expect(screen.getByTestId("hero-figure-detail")).toHaveTextContent("$59/day left");
  });
});

describe("StatTile", () => {
  it("shows value and an upward delta with an arrow and the word Up", () => {
    render(
      <StatTile label="Net worth" value={25400} delta={{ amount: 1200, label: "vs last month" }} />,
    );
    expect(screen.getByTestId("stat-tile-value")).toHaveTextContent("$25,400.00");
    const delta = screen.getByTestId("stat-tile-delta");
    expect(delta).toHaveTextContent("↑");
    expect(delta).toHaveTextContent("Up");
    expect(delta).toHaveTextContent("$1,200.00 vs last month");
  });

  it("shows a downward delta unsigned with a down arrow", () => {
    render(
      <StatTile label="Net worth" value={1} delta={{ amount: -300, label: "vs last month" }} />,
    );
    expect(screen.getByTestId("stat-tile-delta")).toHaveTextContent("↓");
    expect(screen.getByTestId("stat-tile-delta")).toHaveTextContent("Down");
    expect(screen.getByTestId("stat-tile-delta")).toHaveTextContent("$300.00 vs last month");
  });

  it("says so when there is no change or nothing to compare with", () => {
    const { rerender } = render(
      <StatTile label="Net worth" value={5} delta={{ amount: 0, label: "vs last month" }} />,
    );
    expect(screen.getByTestId("stat-tile-delta")).toHaveTextContent("No change vs last month");
    rerender(
      <StatTile label="Net worth" value={5} delta={{ amount: null, label: "vs last month" }} />,
    );
    expect(screen.getByTestId("stat-tile-delta")).toHaveTextContent("No comparison");
  });

  it("shows a dash for an unknown value and hides the sparkline from assistive tech", () => {
    const { rerender } = render(<StatTile label="Net worth" value={null} />);
    expect(screen.getByLabelText("Net worth")).toHaveTextContent("—");
    rerender(<StatTile label="Net worth" value={3} sparkline={[1, 2, 3]} />);
    expect(screen.getByTestId("stat-tile-sparkline")).toHaveAttribute("aria-hidden", "true");
    expect(screen.getByTestId("stat-tile-sparkline").querySelector("svg")).toBeInTheDocument();
  });
});
