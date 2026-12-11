import type { Meta, StoryObj } from "@storybook/react-vite";

import { Button } from "@/components/ui/button";

import { PageHeader } from "./page-header";

/** The page's single <h1> (BLU-006 §11). */
const meta = {
  title: "Layout/PageHeader",
  component: PageHeader,
  args: { title: "Goals", description: "Savings goals, sinking funds and spending limits." },
} satisfies Meta<typeof PageHeader>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const WithAction: Story = { args: { actions: <Button>New goal</Button> } };

export const LongTitle: Story = {
  args: { title: "Savings for upcoming expenses and irregular annual bills" },
};

export const Dark: Story = {
  args: { actions: <Button>New goal</Button> },
  parameters: { theme: "dark" },
};

export const Mobile: Story = {
  args: { actions: <Button>New goal</Button> },
  globals: { viewport: { value: "mobile1", isRotated: false } },
};
