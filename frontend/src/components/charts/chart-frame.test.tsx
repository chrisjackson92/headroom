import { screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { installChartLayout } from "@/test/chart-layout";
import { renderWithProviders } from "@/test/render";

import { ChartFrame } from "./chart-frame";
import {
  ASSET_ROWS,
  ASSET_SERIES,
  CATEGORY_ROWS,
  CATEGORY_SERIES,
  formatSeriesMoney,
  NET_WORTH_SERIES,
} from "./chart-fixtures";
import { TrendLine } from "./trend-line";
import { useSeriesVisibility } from "./use-series-visibility";

function Harness() {
  const { hidden, toggle } = useSeriesVisibility(ASSET_SERIES);
  return (
    <ChartFrame
      title="Assets and liabilities"
      rows={ASSET_ROWS}
      series={ASSET_SERIES}
      format={formatSeriesMoney}
      rowHeader="Month"
      hidden={hidden}
      onToggleSeries={toggle}
    >
      <TrendLine
        label="Assets and liabilities"
        rows={ASSET_ROWS}
        series={ASSET_SERIES}
        hidden={hidden}
        format={formatSeriesMoney}
      />
    </ChartFrame>
  );
}

describe("ChartFrame (BLU-004 §7.4)", () => {
  installChartLayout();

  it("titles the chart and shows a legend for two or more series", () => {
    renderWithProviders(<Harness />);
    expect(screen.getByRole("heading", { name: "Assets and liabilities" })).toBeInTheDocument();
    expect(screen.getByRole("list", { name: "Legend" })).toBeInTheDocument();
  });

  it("has no legend for a single series (the title names it)", () => {
    renderWithProviders(
      <ChartFrame
        title="Net worth"
        rows={ASSET_ROWS}
        series={NET_WORTH_SERIES}
        format={formatSeriesMoney}
      >
        <p>chart</p>
      </ChartFrame>,
    );
    expect(screen.queryByRole("list", { name: "Legend" })).not.toBeInTheDocument();
  });

  it("View as table shows every row and series, matching the chart data", async () => {
    const { user } = renderWithProviders(<Harness />);
    await user.click(screen.getByRole("button", { name: "View as table" }));
    const table = screen.getByRole("table", { name: "Assets and liabilities" });
    expect(within(table).getAllByRole("row")).toHaveLength(ASSET_ROWS.length + 1);
    expect(within(table).getByRole("columnheader", { name: "Liabilities" })).toBeInTheDocument();
    expect(within(table).getByRole("rowheader", { name: "Jan 2026" })).toBeInTheDocument();
    expect(within(table).getAllByText("$50,000.00").length).toBeGreaterThan(0);
    await user.click(screen.getByRole("button", { name: "View as chart" }));
    expect(screen.getByTestId("trend-line")).toBeInTheDocument();
  });

  it("hiding a series keeps every other colour and removes only that line", async () => {
    const { user, container } = renderWithProviders(<Harness />);
    const strokes = () =>
      [...container.querySelectorAll<SVGPathElement>("path.recharts-line-curve")].map((p) =>
        p.getAttribute("stroke"),
      );
    expect(strokes()).toEqual(["var(--chart-1)", "var(--chart-2)"]);
    await user.click(screen.getByTestId("chart-frame-legend-toggle-assets"));
    expect(strokes()).toEqual(["var(--chart-2)"]);
    expect(screen.getByTestId("chart-frame-legend-toggle-assets")).toHaveAttribute(
      "aria-pressed",
      "false",
    );
  });

  it("will not hide the last visible series", async () => {
    const { user } = renderWithProviders(<Harness />);
    await user.click(screen.getByTestId("chart-frame-legend-toggle-assets"));
    await user.click(screen.getByTestId("chart-frame-legend-toggle-liabilities"));
    expect(screen.getByTestId("chart-frame-legend-toggle-liabilities")).toHaveAttribute(
      "aria-pressed",
      "true",
    );
  });

  it("shows words, not an empty plot, when there is no data", () => {
    renderWithProviders(
      <ChartFrame title="Net worth" rows={[]} series={NET_WORTH_SERIES} format={formatSeriesMoney}>
        <p>chart</p>
      </ChartFrame>,
    );
    expect(screen.getByTestId("chart-frame-empty")).toHaveTextContent(/no data to chart/i);
    expect(screen.queryByRole("button", { name: "View as table" })).not.toBeInTheDocument();
  });

  it("offers patterns and passes the choice to the chart", async () => {
    const { user } = renderWithProviders(
      <ChartFrame
        title="Categories"
        rows={CATEGORY_ROWS}
        series={CATEGORY_SERIES}
        format={formatSeriesMoney}
        texturable
      >
        {({ textured }) => <p data-testid="textured">{String(textured)}</p>}
      </ChartFrame>,
    );
    expect(screen.getByTestId("textured")).toHaveTextContent("false");
    await user.click(screen.getByRole("button", { name: "Use patterns" }));
    expect(screen.getByTestId("textured")).toHaveTextContent("true");
  });

  it("exposes no second-axis option anywhere in the kit (BLU-004 §7.3)", () => {
    const files = import.meta.glob("./*.tsx", { query: "?raw", import: "default", eager: true });
    const sources = Object.entries(files).filter(([name]) => !name.includes(".test."));
    for (const [, source] of sources) {
      expect(String(source)).not.toMatch(/yAxisId|orientation="right"/);
    }
    expect(sources.length).toBeGreaterThan(5);
  });
});
