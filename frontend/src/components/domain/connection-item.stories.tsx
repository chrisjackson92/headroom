import type { Meta, StoryObj } from "@storybook/react-vite";

import { fixtureConnection } from "@/test/fixtures";

import { ConnectionItem } from "./connection-item";

/**
 * One linked account (T-044). Loading, empty and error are the page's `DataBoundary` states;
 * this component covers each connection STATUS.
 */
const meta = {
  title: "Domain/ConnectionItem",
  component: ConnectionItem,
  args: { connection: fixtureConnection(), timeZone: "America/New_York" },
  decorators: [
    (Story) => (
      <ul className="max-w-xl">
        <Story />
      </ul>
    ),
  ],
} satisfies Meta<typeof ConnectionItem>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {
  args: { connection: fixtureConnection({ lastSyncedAt: new Date().toISOString() }) },
};

/** Edge: data older than 24 hours is stated with its date. */
export const Stale: Story = {};

export const NeedsReconnecting: Story = {
  args: {
    connection: fixtureConnection({
      status: "reauthRequired",
      statusMessage: "Your bank needs you to sign in again before we can import.",
    }),
  },
};

export const ProblemSyncing: Story = {
  args: {
    connection: fixtureConnection({
      status: "error",
      statusMessage: "We couldn’t reach this bank. We’ll keep trying.",
    }),
  },
};

export const Disconnected: Story = {
  args: { connection: fixtureConnection({ status: "disconnected" }) },
};

export const NeverSynced: Story = {
  args: { connection: fixtureConnection({ lastSyncedAt: null }) },
};

/** Edge: a long institution name and many accounts. */
export const LongContent: Story = {
  args: {
    connection: fixtureConnection({
      institutionName:
        "The First National Cooperative Savings and Credit Union of Greater Springfield",
    }),
  },
};

export const Production: Story = {
  args: { connection: fixtureConnection({ environment: "production" }) },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = {
  args: {
    connection: fixtureConnection({ status: "reauthRequired", statusMessage: "Sign in again." }),
  },
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
