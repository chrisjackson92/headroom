import type { Meta, StoryObj } from "@storybook/react-vite";

import { HeroFigure } from "./hero-figure";
import { Meter } from "./meter";
import { StatTile } from "./stat-tile";

/** The two "not a chart" forms: a hero figure and a stat tile (BLU-004 §7.3). */
const meta = {
  title: "Charts/HeroAndStat",
  component: StatTile,
  args: {
    label: "Net worth",
    value: 25400,
    delta: { amount: 1200, label: "vs last month" },
    sparkline: [20, 21, 21.5, 22, 23, 22.5, 24, 24.5, 25, 25.2, 25.3, 25.4],
  },
} satisfies Meta<typeof StatTile>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Tile: Story = {};

export const TileDown: Story = { args: { delta: { amount: -300, label: "vs last month" } } };

/** Edge: no value yet and nothing to compare with. */
export const TileEmpty: Story = {
  args: { value: null, delta: { amount: null, label: "vs last month" }, sparkline: [] },
};

export const Hero: Story = {
  render: () => (
    <HeroFigure
      label="Safe to spend"
      amount={1840}
      detail="$59/day left for flexible spending"
      meter={<Meter label="Flexible spending" value={820} max={2660} />}
    />
  ),
};

export const HeroNegative: Story = {
  render: () => (
    <HeroFigure
      label="Safe to spend"
      amount={-85}
      detail="Bills and savings are $85 more than expected income this month."
    />
  ),
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
