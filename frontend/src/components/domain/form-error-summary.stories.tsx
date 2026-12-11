import type { Meta, StoryObj } from "@storybook/react-vite";

import { FormErrorSummary } from "./form-error-summary";

/** The GOV.UK error summary: takes focus on a failed submit (BLU-006 §7). */
const meta = {
  title: "Domain/FormErrorSummary",
  component: FormErrorSummary,
  args: { items: [{ field: "email", message: "Enter your email address" }] },
} satisfies Meta<typeof FormErrorSummary>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const Several: Story = {
  args: {
    items: [
      { field: "email", message: "Enter your email address" },
      { field: "password", message: "Password must be at least 12 characters" },
      { message: "Something went wrong. Try again in a moment." },
    ],
  },
};

export const LongMessage: Story = {
  args: {
    items: [
      {
        field: "password",
        message:
          "This password has appeared in a known data breach, so it is not safe to use. Choose a different one.",
      },
    ],
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = {
  args: Several.args ?? {},
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
