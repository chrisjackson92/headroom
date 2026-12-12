import type { Meta, StoryObj } from "@storybook/react-vite";

import { fixtureAccount } from "@/test/fixtures";

import { AccountRow } from "./account-row";

const saved = (): Promise<unknown> => Promise.resolve();

/** One account with its balance and settings. Rename and 422 handling are covered in `account-row.test.tsx`. */
const meta = {
  title: "Domain/AccountRow",
  component: AccountRow,
  args: { account: fixtureAccount(), onChange: saved },
  decorators: [
    (Story) => (
      <ul className="max-w-xl">
        <Story />
      </ul>
    ),
  ],
} satisfies Meta<typeof AccountRow>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

/** A liability's balance is what is owed, said in words. */
export const CreditCard: Story = {
  args: {
    account: fixtureAccount({
      name: "Plaid Credit Card",
      type: "credit",
      subtype: "credit card",
      classification: "liability",
      currentBalance: 410,
      creditLimit: 2000,
      mask: "3333",
    }),
  },
};

/** Empty: no balance reported yet. */
export const NoBalance: Story = { args: { account: fixtureAccount({ currentBalance: null }) } };

/** Error: the change was refused; the message sits under the row. */
export const ChangeRefused: Story = {
  args: { onChange: () => Promise.reject(new Error("refused")) },
  play: async ({ canvas, userEvent }) => {
    await userEvent.click(canvas.getByText(/Manage/));
    await userEvent.click(canvas.getByLabelText("Counts in budgets"));
    await canvas.findByRole("alert");
  },
};

/** Edge: hidden, left out of net worth and closed, and a very long name. */
export const SwitchedOff: Story = {
  args: {
    account: fixtureAccount({
      name: "The Everyday Rewards Plus Premier Checking Account With a Very Long Name Indeed",
      isHidden: true,
      includeInNetWorth: false,
      includeInBudget: false,
      closedAt: "2026-11-01T00:00:00Z",
    }),
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
