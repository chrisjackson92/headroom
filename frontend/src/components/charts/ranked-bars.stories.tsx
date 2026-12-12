import type { Meta, StoryObj } from "@storybook/react-vite";

import { formatSeriesMoney, LONG_LABEL_ROWS, RANKED_ROWS, RANKED_SERIES } from "./chart-fixtures";
import { ChartFrame } from "./chart-frame";
import { RankedBars } from "./ranked-bars";

/** Ranked horizontal bars with a budget tick per bar (BLU-004 §7.3). */
const meta = {
  title: "Charts/RankedBars",
  component: RankedBars,
  args: {
    label: "Spending by category",
    rows: RANKED_ROWS,
    series: RANKED_SERIES,
    format: formatSeriesMoney,
  },
} satisfies Meta<typeof RankedBars>;

export default meta;
type Story = StoryObj<typeof meta>;

function Framed({ rows = RANKED_ROWS }: { rows?: typeof RANKED_ROWS }) {
  return (
    <ChartFrame
      title="Spending by category"
      rows={rows}
      series={RANKED_SERIES}
      format={formatSeriesMoney}
      rowHeader="Category"
    >
      <RankedBars
        label="Spending by category"
        rows={rows}
        series={RANKED_SERIES}
        format={formatSeriesMoney}
      />
    </ChartFrame>
  );
}

export const Default: Story = { render: () => <Framed /> };

export const Empty: Story = { render: () => <Framed rows={[]} /> };

/** Edge: long names are cut on the axis; the tooltip, table and readout keep the full name. */
export const LongLabels: Story = { render: () => <Framed rows={LONG_LABEL_ROWS} /> };

export const Dark: Story = { render: () => <Framed />, parameters: { theme: "dark" } };

export const Mobile: Story = {
  render: () => <Framed rows={LONG_LABEL_ROWS} />,
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
