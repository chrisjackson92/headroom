import type { Meta, StoryObj } from "@storybook/react-vite";

import { MoneyText } from "./money-text";

/** Money display rules (BLU-006 §4). Loading/empty/error do not apply: MoneyText is a leaf. */
const meta = {
  title: "Domain/MoneyText",
  component: MoneyText,
  args: { amount: 1234.56 },
  argTypes: { sign: { control: "inline-radio", options: ["auto", "always", "never"] } },
} satisfies Meta<typeof MoneyText>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const Outflow: Story = { args: { amount: -42.1 } };

export const TransactionInflow: Story = { args: { amount: 2310, sign: "always" } };

export const BalanceUnsigned: Story = { args: { amount: -3481.22, sign: "never" } };

/** Edge: a very large value and a missing (non-finite) value. */
export const Edge: Story = {
  render: () => (
    <ul className="flex flex-col gap-2">
      <li>
        <MoneyText amount={987654321.99} />
      </li>
      <li>
        <MoneyText amount={Number.NaN} data-testid="money-missing" />
      </li>
    </ul>
  ),
};

export const Dark: Story = { args: { amount: -42.1 }, parameters: { theme: "dark" } };

export const Mobile: Story = {
  args: { amount: 2310, sign: "always" },
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
