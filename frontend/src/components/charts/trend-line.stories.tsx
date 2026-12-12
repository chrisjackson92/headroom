import type { Meta, StoryObj } from "@storybook/react-vite";

import { ASSET_ROWS, ASSET_SERIES, formatSeriesMoney } from "./chart-fixtures";
import { ChartFrame } from "./chart-frame";
import { TrendLine } from "./trend-line";
import { useSeriesVisibility } from "./use-series-visibility";

/**
 * Line chart on one y-axis (BLU-004 §7.3). Shown inside `ChartFrame` so the legend, the legend
 * toggles and "View as table" are visible. Loading and error belong to the page's
 * `DataBoundary`, not to the plot.
 */
const meta = {
  title: "Charts/TrendLine",
  component: TrendLine,
  args: {
    label: "Assets and liabilities",
    rows: ASSET_ROWS,
    series: ASSET_SERIES,
    format: formatSeriesMoney,
  },
} satisfies Meta<typeof TrendLine>;

export default meta;
type Story = StoryObj<typeof meta>;

function Framed({ rows = ASSET_ROWS }: { rows?: typeof ASSET_ROWS }) {
  const { hidden, toggle } = useSeriesVisibility(ASSET_SERIES);
  return (
    <ChartFrame
      title="Assets and liabilities"
      rows={rows}
      series={ASSET_SERIES}
      format={formatSeriesMoney}
      rowHeader="Month"
      hidden={hidden}
      onToggleSeries={toggle}
    >
      <TrendLine
        label="Assets and liabilities"
        rows={rows}
        series={ASSET_SERIES}
        hidden={hidden}
        format={formatSeriesMoney}
      />
    </ChartFrame>
  );
}

export const Default: Story = { render: () => <Framed /> };

export const Empty: Story = { render: () => <Framed rows={[]} /> };

/** Edge: a year of daily points (no per-point markers; crosshair on hover). */
export const Dense: Story = {
  render: () => (
    <Framed
      rows={Array.from({ length: 365 }, (_, i) => ({
        id: `d${String(i)}`,
        label: `Day ${String(i + 1)}`,
        values: { assets: 50000 + i * 40, liabilities: 21000 - i * 10 },
      }))}
    />
  ),
};

export const Dark: Story = { render: () => <Framed />, parameters: { theme: "dark" } };

export const Mobile: Story = {
  render: () => <Framed />,
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
