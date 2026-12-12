import type { Meta, StoryObj } from "@storybook/react-vite";

import { Meter } from "./meter";
import { MeterList } from "./meter-list";

/** Ratio against its own limit (BLU-004 §7.3). `warning` and `over` add an icon and a word. */
const meta = {
  title: "Charts/Meter",
  component: Meter,
  args: { label: "Dining", value: 412, max: 500 },
} satisfies Meta<typeof Meter>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const Warning: Story = { args: { value: 450, status: "warning" } };

export const Over: Story = { args: { value: 560, status: "over" } };

export const LongLabel: Story = {
  args: { label: "Restaurants, coffee shops and every other place to eat out", status: "warning" },
  decorators: [
    (Story) => (
      <div className="max-w-sm">
        <Story />
      </div>
    ),
  ],
};

const ITEMS = [
  { id: "1", label: "Dining", value: 412, max: 500 },
  { id: "2", label: "Groceries", value: 470, max: 500, status: "warning" as const },
  { id: "3", label: "Fun", value: 160, max: 150, status: "over" as const },
];

export const List: Story = { render: () => <MeterList label="Spending limits" items={ITEMS} /> };

/** Edge: an empty list renders nothing; the page shows its own empty state. */
export const EmptyList: Story = {
  render: () => (
    <div>
      <MeterList label="Spending limits" items={[]} />
      <p className="text-text-secondary">No spending limits yet.</p>
    </div>
  ),
};

export const Dark: Story = {
  render: () => <MeterList label="Spending limits" items={ITEMS} />,
  parameters: { theme: "dark" },
};

export const Mobile: Story = {
  render: () => <MeterList label="Spending limits" items={ITEMS} />,
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
