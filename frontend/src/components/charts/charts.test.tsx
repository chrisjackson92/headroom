import { act, fireEvent, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { installChartLayout } from "@/test/chart-layout";
import { renderWithProviders } from "@/test/render";

import {
  ASSET_ROWS,
  ASSET_SERIES,
  CATEGORY_ROWS,
  CATEGORY_SERIES,
  formatSeriesMoney,
  INCOME_ROWS,
  INCOME_SERIES,
  LONG_LABEL_ROWS,
  NET_WORTH_SERIES,
  RANKED_ROWS,
  RANKED_SERIES,
  YEAR_SERIES,
} from "./chart-fixtures";
import { GroupedColumns } from "./grouped-columns";
import { RankedBars } from "./ranked-bars";
import { StackedColumns } from "./stacked-columns";
import { TrendArea } from "./trend-area";
import { TrendLine } from "./trend-line";

installChartLayout();

const common = { format: formatSeriesMoney, label: "Chart" } as const;

describe("TrendLine and TrendArea", () => {
  it("draws one line per series with fixed slot colours and 2 px strokes", () => {
    const { container } = renderWithProviders(
      <TrendLine {...common} rows={ASSET_ROWS} series={ASSET_SERIES} />,
    );
    const lines = container.querySelectorAll("path.recharts-line-curve");
    expect([...lines].map((l) => l.getAttribute("stroke"))).toEqual([
      "var(--chart-1)",
      "var(--chart-2)",
    ]);
    expect(lines[0]).toHaveAttribute("stroke-width", "2");
  });

  it("has a single y-axis (no dual axis, BLU-004 §7.3)", () => {
    const { container } = renderWithProviders(
      <TrendLine {...common} rows={ASSET_ROWS} series={ASSET_SERIES} />,
    );
    expect(container.querySelectorAll(".recharts-yAxis")).toHaveLength(1);
  });

  it("draws an area with the series colour, and a pattern fill when textured", () => {
    const { container, rerender } = renderWithProviders(
      <TrendArea {...common} rows={ASSET_ROWS} series={NET_WORTH_SERIES} />,
    );
    expect(container.querySelector("path.recharts-area-curve")).toHaveAttribute(
      "stroke",
      "var(--chart-1)",
    );
    rerender(<TrendArea {...common} rows={ASSET_ROWS} series={NET_WORTH_SERIES} textured />);
    expect(container.querySelector("pattern")).toBeInTheDocument();
    expect(container.querySelector("path.recharts-area-area")?.getAttribute("fill")).toMatch(
      /^url\(#tx-/,
    );
  });

  it("keyboard: focus announces the first point, arrows move and announce values", () => {
    renderWithProviders(<TrendLine {...common} rows={ASSET_ROWS} series={ASSET_SERIES} />);
    const slider = screen.getByRole("slider", { name: /Chart/ });
    const readout = screen.getByRole("status");
    expect(readout).toHaveTextContent("");
    act(() => {
      slider.focus();
    });
    expect(readout).toHaveTextContent("Jan 2026: Assets $50,000.00, Liabilities $21,000.00");
    expect(slider).toHaveAttribute(
      "aria-valuetext",
      "Jan 2026: Assets $50,000.00, Liabilities $21,000.00",
    );
    fireEvent.keyDown(slider, { key: "ArrowRight" });
    expect(readout).toHaveTextContent("Feb 2026");
    fireEvent.keyDown(slider, { key: "End" });
    expect(readout).toHaveTextContent("Jun 2026");
    fireEvent.keyDown(slider, { key: "ArrowRight" });
    expect(readout).toHaveTextContent("Jun 2026");
    fireEvent.keyDown(slider, { key: "Home" });
    expect(readout).toHaveTextContent("Jan 2026");
    fireEvent.keyDown(slider, { key: "ArrowLeft" });
    expect(readout).toHaveTextContent("Jan 2026");
    fireEvent.keyDown(slider, { key: "Escape" });
    expect(readout).toHaveTextContent("");
  });

  it("ignores other keys and clears the readout on blur", () => {
    renderWithProviders(<TrendLine {...common} rows={ASSET_ROWS} series={ASSET_SERIES} />);
    const slider = screen.getByRole("slider");
    fireEvent.keyDown(slider, { key: "a" });
    expect(screen.getByRole("status")).toHaveTextContent("");
    fireEvent.keyDown(slider, { key: "ArrowLeft" });
    expect(screen.getByRole("status")).toHaveTextContent("Jun 2026");
    fireEvent.change(slider, { target: { value: "2" } });
    expect(screen.getByRole("status")).toHaveTextContent("Mar 2026");
    fireEvent.blur(slider);
    expect(screen.getByRole("status")).toHaveTextContent("");
  });

  it("describes only the visible series in the readout", () => {
    renderWithProviders(
      <TrendLine
        {...common}
        rows={ASSET_ROWS}
        series={ASSET_SERIES}
        hidden={new Set(["assets"])}
      />,
    );
    fireEvent.keyDown(screen.getByRole("slider"), { key: "Home" });
    expect(screen.getByRole("status")).toHaveTextContent("Jan 2026: Liabilities $21,000.00");
  });
});

describe("column charts", () => {
  it("stacks every visible series in slot order with a 2 px surface gap", () => {
    const { container } = renderWithProviders(
      <StackedColumns {...common} rows={CATEGORY_ROWS} series={CATEGORY_SERIES} />,
    );
    const layers = container.querySelectorAll(".recharts-bar");
    expect(layers).toHaveLength(4);
    const rect = container.querySelector(".recharts-bar-rectangle path");
    expect(rect).toHaveAttribute("stroke", "var(--surface)");
    expect(rect).toHaveAttribute("stroke-width", "2");
  });

  it("draws the net line on the same single axis as grouped columns", () => {
    const { container } = renderWithProviders(
      <GroupedColumns {...common} rows={INCOME_ROWS} series={INCOME_SERIES} />,
    );
    expect(container.querySelectorAll(".recharts-bar")).toHaveLength(2);
    const net = container.querySelector("path.recharts-line-curve");
    expect(net).toHaveAttribute("stroke", "var(--text-primary)");
    expect(container.querySelectorAll(".recharts-yAxis")).toHaveLength(1);
  });

  it("prior year is the neutral grey (emphasis form)", () => {
    const { container } = renderWithProviders(
      <GroupedColumns
        {...common}
        rows={CATEGORY_ROWS.map((r) => ({ ...r, values: { current: 10, prior: 8 } }))}
        series={YEAR_SERIES}
      />,
    );
    const fills = [...container.querySelectorAll(".recharts-bar-rectangle path")].map((p) =>
      p.getAttribute("fill"),
    );
    expect(new Set(fills)).toEqual(new Set(["var(--chart-1)", "var(--chart-deemphasis)"]));
  });

  it("uses pattern fills when textured", () => {
    const { container } = renderWithProviders(
      <StackedColumns {...common} rows={CATEGORY_ROWS} series={CATEGORY_SERIES} textured />,
    );
    expect(container.querySelectorAll("pattern")).toHaveLength(4);
  });
});

describe("RankedBars", () => {
  it("draws one bar per row, direct value labels, and a marker tick per bar", () => {
    const { container } = renderWithProviders(
      <RankedBars {...common} rows={RANKED_ROWS} series={RANKED_SERIES} />,
    );
    expect(container.querySelectorAll(".recharts-bar-rectangle")).toHaveLength(3);
    expect(container.querySelectorAll('[data-testid="ranked-bars-marker"]')).toHaveLength(3);
    expect(screen.getByText("$1,800.00")).toBeInTheDocument();
  });

  it("cuts long labels on the axis but keeps the full name for the keyboard readout", () => {
    const { container } = renderWithProviders(
      <RankedBars {...common} rows={LONG_LABEL_ROWS} series={RANKED_SERIES} />,
    );
    expect(container.textContent).toContain("Restaurants, co…");
    fireEvent.keyDown(screen.getByRole("slider"), { key: "Home" });
    expect(screen.getByRole("status")).toHaveTextContent(
      "Restaurants, coffee shops and other places to eat out: Spent $640.00, Budget $500.00",
    );
  });

  it("renders nothing without a bar series", () => {
    const { container } = renderWithProviders(
      <RankedBars {...common} rows={RANKED_ROWS} series={[]} />,
    );
    expect(container).toBeEmptyDOMElement();
  });
});
