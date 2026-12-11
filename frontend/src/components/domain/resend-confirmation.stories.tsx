import type { Meta, StoryObj } from "@storybook/react-vite";

import { ResendConfirmation } from "./resend-confirmation";

/** "Send a new link" for a confirmation email. Never reveals whether an account exists. */
const meta = {
  title: "Domain/ResendConfirmation",
  component: ResendConfirmation,
  args: { email: "ada@example.com" },
} satisfies Meta<typeof ResendConfirmation>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const LongAddress: Story = {
  args: { email: "a.very.long.email.address.for.testing@some-long-subdomain.example.com" },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
