import type { Meta, StoryObj } from "@storybook/react-vite";

import { PasswordField } from "./password-field";
import { TextField } from "./text-field";

/** A labelled input with hint and inline error, GOV.UK style (BLU-006 §7). */
const meta = {
  title: "Domain/TextField",
  component: TextField,
  args: { name: "email", label: "Email address", type: "email", autoComplete: "username" },
} satisfies Meta<typeof TextField>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const WithHint: Story = { args: { hint: "We only use it to sign you in." } };

export const WithError: Story = {
  args: { error: "Enter an email address in the correct format, like name@example.com" },
};

export const Optional: Story = {
  args: { name: "note", label: "Note", type: "text", optional: true },
};

export const LongContent: Story = {
  args: {
    label: "A very long label that wraps onto a second line on narrow screens to test layout",
    hint: "A long hint that explains the field in more detail than most people will ever need to read.",
    error: "A long error message that also wraps and must stay readable next to its icon.",
  },
};

export const Password: Story = {
  render: () => (
    <PasswordField
      name="password"
      label="Password"
      hint="Use at least 12 characters."
      autoComplete="new-password"
    />
  ),
};

export const PasswordWithError: Story = {
  render: () => (
    <PasswordField
      name="password"
      label="Password"
      error="Password must be at least 12 characters"
      autoComplete="new-password"
    />
  ),
};

export const Dark: Story = {
  args: { error: "Enter your email address" },
  parameters: { theme: "dark" },
};

export const Mobile: Story = {
  args: { hint: "We only use it to sign you in.", error: "Enter your email address" },
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
