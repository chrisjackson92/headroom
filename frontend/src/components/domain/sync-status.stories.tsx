import type { Meta, StoryObj } from "@storybook/react-vite";

import { SyncStatusView } from "./sync-status";

/** The top-bar sync indicator. `SyncStatus` (the connected wrapper) is covered in `sync-status.test.tsx`. */
const meta = {
  title: "Domain/SyncStatus",
  component: SyncStatusView,
  args: { summary: { kind: "synced", text: "Synced Dec 10, 2026, 3:04 PM" } },
} satisfies Meta<typeof SyncStatusView>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const Syncing: Story = { args: { summary: { kind: "syncing", text: "Syncing…" } } };

/** Error state: the connection needs the user; the link carries the connection id. */
export const NeedsReconnect: Story = {
  args: {
    summary: {
      kind: "reconnect",
      text: "Reconnect First Platypus Bank",
      connectionId: "0193f1b2-7c4e-7a10-8000-0000000000c1",
      institutionName: "First Platypus Bank",
    },
  },
};

export const Stale: Story = {
  args: { summary: { kind: "stale", text: "Your data is from Dec 7, 2026, 9:00 AM" } },
};

/** Empty: no connections, nothing is said. */
export const Empty: Story = { args: { summary: { kind: "none" } } };

/** Edge: a long institution name truncates instead of pushing the user menu off screen. */
export const LongName: Story = {
  decorators: [
    (Story) => (
      <div className="w-48">
        <Story />
      </div>
    ),
  ],
  args: {
    summary: {
      kind: "reconnect",
      text: "Reconnect The First National Cooperative Savings and Credit Union",
      connectionId: "0193f1b2-7c4e-7a10-8000-0000000000c1",
      institutionName: "The First National Cooperative Savings and Credit Union",
    },
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
