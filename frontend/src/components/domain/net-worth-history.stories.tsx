import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState } from "react";

import type { NetWorthPointDto } from "@/lib/api/types";
import { shiftDate } from "@/lib/dates";
import type { HistoryView, RangeKey } from "@/lib/net-worth-range";
import { fixtureHistory } from "@/test/fixtures";

import { NetWorthHistory } from "./net-worth-history";

/** Net worth history with its range and view filters (state is held here; the route keeps it in the URL). */
const meta = {
  title: "Domain/NetWorthHistory",
  component: NetWorthHistory,
  args: {
    points: fixtureHistory(),
    range: "1y",
    view: "net",
    onRange: () => undefined,
    onView: () => undefined,
  },
  render: (args) => <Stateful {...args} />,
} satisfies Meta<typeof NetWorthHistory>;

export default meta;
type Story = StoryObj<typeof meta>;

function Stateful(args: {
  points: readonly NetWorthPointDto[];
  range: RangeKey;
  view: HistoryView;
}) {
  const [range, setRange] = useState(args.range);
  const [view, setView] = useState(args.view);
  return (
    <NetWorthHistory
      points={args.points}
      range={range}
      view={view}
      onRange={setRange}
      onView={setView}
    />
  );
}

export const Default: Story = {};

export const AssetsAndLiabilities: Story = { args: { view: "split" } };

/** Empty: no snapshots yet; the range filter stays. */
export const Empty: Story = { args: { points: [] } };

/** Edge: 90 daily points and a net worth that goes negative. */
export const NegativeAndDense: Story = {
  args: {
    range: "3m",
    points: Array.from({ length: 90 }, (_, index) => ({
      date: shiftDate("2026-09-01", index),
      assets: 1000 + index * 10,
      liabilities: 3000,
      netWorth: -2000 + index * 10,
    })),
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
