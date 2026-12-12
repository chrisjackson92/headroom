import type { Meta, StoryObj } from "@storybook/react-vite";

import { SyncButton } from "./sync-button";

/** "Sync now". The 429 countdown and the 409 reconnect message are covered in `connection-item.test.tsx`. */
const meta = {
  title: "Domain/SyncButton",
  component: SyncButton,
  args: {
    connectionId: "0193f1b2-7c4e-7a10-8000-0000000000c1",
    institutionName: "First Platypus Bank",
  },
} satisfies Meta<typeof SyncButton>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

/** Edge: a long institution name only changes the screen-reader text. */
export const LongName: Story = {
  args: { institutionName: "The First National Cooperative Savings and Credit Union" },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
