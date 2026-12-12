import type { Meta, StoryObj } from "@storybook/react-vite";

import { fixtureAccount, fixtureNetWorth } from "@/test/fixtures";

import { AccountGroups } from "./account-groups";

const saved = (): Promise<unknown> => Promise.resolve();

/** Accounts grouped by type, with the server's totals. */
const meta = {
  title: "Domain/AccountGroups",
  component: AccountGroups,
  args: {
    accounts: [
      fixtureAccount(),
      fixtureAccount({
        id: "0193f1b2-7c4e-7a10-8000-0000000000a2",
        name: "Plaid Saving",
        mask: "1111",
      }),
      fixtureAccount({
        id: "0193f1b2-7c4e-7a10-8000-0000000000a3",
        name: "Plaid Credit Card",
        type: "credit",
        classification: "liability",
        currentBalance: 410,
      }),
    ],
    totals: fixtureNetWorth().byType,
    onChange: saved,
  },
} satisfies Meta<typeof AccountGroups>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

/** Empty: no accounts, so no groups. */
export const Empty: Story = { args: { accounts: [] } };

/** Error-adjacent: net worth failed, so groups show without totals. */
export const NoTotals: Story = { args: { totals: undefined } };

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
