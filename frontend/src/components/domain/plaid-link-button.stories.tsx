import type { Meta, StoryObj } from "@storybook/react-vite";

import { PlaidLinkButton } from "./plaid-link-button";

/**
 * Starts Plaid Link. Nothing third-party loads until the button is pressed, so these stories
 * never touch Plaid; the link-token, exchange and error paths are covered by the unit tests
 * (`plaid-link-button.test.tsx`) against mocked routes.
 */
const meta = {
  title: "Domain/PlaidLinkButton",
  component: PlaidLinkButton,
  args: { environment: "sandbox", children: "Link a sandbox account" },
} satisfies Meta<typeof PlaidLinkButton>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const Real: Story = { args: { environment: "production", children: "Link a real account" } };

export const Reconnect: Story = {
  args: {
    connectionId: "0193f1b2-7c4e-7a10-8000-0000000000c1",
    variant: "outline",
    children: "Reconnect",
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
