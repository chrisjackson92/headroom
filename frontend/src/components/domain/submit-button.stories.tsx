import type { Meta, StoryObj } from "@storybook/react-vite";

import { SubmitButton } from "./submit-button";

/** The form's one primary action, with a pending state. */
const meta = {
  title: "Domain/SubmitButton",
  component: SubmitButton,
  args: { children: "Create account", pendingLabel: "Creating account…" },
} satisfies Meta<typeof SubmitButton>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const Pending: Story = { args: { pending: true } };

export const Disabled: Story = { args: { disabled: true } };

export const LongLabel: Story = {
  args: { children: "Create my Headroom account and send the confirmation email" },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
