import type { Meta, StoryObj } from "@storybook/react-vite";

import { fixtureHistory, fixtureNetWorth } from "@/test/fixtures";

import { NetWorthSummary } from "./net-worth-summary";

/** Net worth now, from `/net-worth`. */
const meta = {
  title: "Domain/NetWorthSummary",
  component: NetWorthSummary,
  args: {
    netWorth: fixtureNetWorth(),
    sparkline: fixtureHistory().map((point) => point.netWorth),
  },
} satisfies Meta<typeof NetWorthSummary>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

/** Empty: no history yet, so no sparkline and no comparison. */
export const NewUser: Story = {
  args: {
    netWorth: fixtureNetWorth({
      changeVsLastMonth: null,
      assets: 0,
      liabilities: 0,
      netWorth: 0,
      byType: [],
    }),
    sparkline: undefined,
  },
};

/** Edge: negative net worth and a fall since last month. */
export const Negative: Story = {
  args: {
    netWorth: fixtureNetWorth({
      assets: 1200,
      liabilities: 9800,
      netWorth: -8600,
      changeVsLastMonth: -430,
    }),
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
