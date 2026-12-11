import type { Meta, StoryObj } from "@storybook/react-vite";

import { StatusMessage } from "./status-message";

/** A polite live region for confirmations that must be announced. */
const meta = {
  title: "Domain/StatusMessage",
  component: StatusMessage,
  args: { message: "Your password has been changed. Sign in with your new password." },
} satisfies Meta<typeof StatusMessage>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const Empty: Story = { args: { message: null } };

export const LongMessage: Story = {
  args: {
    message:
      "You were signed out because you were inactive for a while. Sign in again to pick up where you left off; nothing was lost.",
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
