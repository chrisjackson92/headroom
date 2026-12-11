import type { Meta, StoryObj } from "@storybook/react-vite";

import { Button } from "@/components/ui/button";

import { EmptyState } from "./empty-state";

/** Empty states explain why and offer one action (BLU-006 §5, §6). */
const meta = {
  title: "Domain/EmptyState",
  component: EmptyState,
  args: {
    title: "No transactions yet",
    description: "Link an account to import them automatically.",
    action: <Button>Link account</Button>,
  },
} satisfies Meta<typeof EmptyState>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const TitleOnly: Story = { render: () => <EmptyState title="No goals yet" /> };

export const LongCopy: Story = {
  args: {
    title: "No savings for upcoming expenses yet",
    description:
      "Set aside a little each month for irregular bills such as car registration, insurance renewals and holiday gifts, so they never surprise your budget.",
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
