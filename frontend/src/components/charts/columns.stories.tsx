import type { Meta, StoryObj } from "@storybook/react-vite";

import {
  CATEGORY_ROWS,
  CATEGORY_SERIES,
  formatSeriesMoney,
  INCOME_ROWS,
  INCOME_SERIES,
} from "./chart-fixtures";
import { ChartFrame } from "./chart-frame";
import { GroupedColumns } from "./grouped-columns";
import { StackedColumns } from "./stacked-columns";
import { useSeriesVisibility } from "./use-series-visibility";

/** Stacked and grouped columns (BLU-004 §7.3). The income chart carries its net line on the same axis. */
const meta = {
  title: "Charts/Columns",
  component: StackedColumns,
  args: {
    label: "Spending",
    rows: CATEGORY_ROWS,
    series: CATEGORY_SERIES,
    format: formatSeriesMoney,
  },
} satisfies Meta<typeof StackedColumns>;

export default meta;
type Story = StoryObj<typeof meta>;

function Stacked({ rows = CATEGORY_ROWS }: { rows?: typeof CATEGORY_ROWS }) {
  const { hidden, toggle } = useSeriesVisibility(CATEGORY_SERIES);
  return (
    <ChartFrame
      title="Spending by month"
      rows={rows}
      series={CATEGORY_SERIES}
      format={formatSeriesMoney}
      rowHeader="Month"
      hidden={hidden}
      onToggleSeries={toggle}
      texturable
    >
      {({ textured }) => (
        <StackedColumns
          label="Spending by month"
          rows={rows}
          series={CATEGORY_SERIES}
          hidden={hidden}
          format={formatSeriesMoney}
          textured={textured}
        />
      )}
    </ChartFrame>
  );
}

function Grouped() {
  const { hidden, toggle } = useSeriesVisibility(INCOME_SERIES);
  return (
    <ChartFrame
      title="Income and expenses"
      rows={INCOME_ROWS}
      series={INCOME_SERIES}
      format={formatSeriesMoney}
      rowHeader="Month"
      hidden={hidden}
      onToggleSeries={toggle}
    >
      <GroupedColumns
        label="Income and expenses"
        rows={INCOME_ROWS}
        series={INCOME_SERIES}
        hidden={hidden}
        format={formatSeriesMoney}
      />
    </ChartFrame>
  );
}

export const Stack: Story = { render: () => <Stacked /> };

export const Group: Story = { render: () => <Grouped /> };

export const Empty: Story = { render: () => <Stacked rows={[]} /> };

export const Dark: Story = { render: () => <Stacked />, parameters: { theme: "dark" } };

export const GroupDark: Story = { render: () => <Grouped />, parameters: { theme: "dark" } };

export const Mobile: Story = {
  render: () => <Stacked />,
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
