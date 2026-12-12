import type { Meta, StoryObj } from "@storybook/react-vite";

import { ASSET_ROWS, formatSeriesMoney, NET_WORTH_SERIES } from "./chart-fixtures";
import { ChartFrame } from "./chart-frame";
import { TrendArea } from "./trend-area";

/** Single-series area for net worth history (BLU-004 §7.3). */
const meta = {
  title: "Charts/TrendArea",
  component: TrendArea,
  args: {
    label: "Net worth",
    rows: ASSET_ROWS,
    series: NET_WORTH_SERIES,
    format: formatSeriesMoney,
  },
} satisfies Meta<typeof TrendArea>;

export default meta;
type Story = StoryObj<typeof meta>;

function Framed({ rows = ASSET_ROWS }: { rows?: typeof ASSET_ROWS }) {
  return (
    <ChartFrame
      title="Net worth"
      rows={rows}
      series={NET_WORTH_SERIES}
      format={formatSeriesMoney}
      rowHeader="Month"
      texturable
    >
      {({ textured }) => (
        <TrendArea
          label="Net worth"
          rows={rows}
          series={NET_WORTH_SERIES}
          format={formatSeriesMoney}
          textured={textured}
        />
      )}
    </ChartFrame>
  );
}

export const Default: Story = { render: () => <Framed /> };

export const Empty: Story = { render: () => <Framed rows={[]} /> };

/** Edge: net worth below zero is drawn below the baseline. */
export const Negative: Story = {
  render: () => (
    <Framed
      rows={ASSET_ROWS.map((row, i) => ({ ...row, values: { netWorth: -8000 + i * 2500 } }))}
    />
  ),
};

export const Dark: Story = { render: () => <Framed />, parameters: { theme: "dark" } };

export const Mobile: Story = {
  render: () => <Framed />,
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
