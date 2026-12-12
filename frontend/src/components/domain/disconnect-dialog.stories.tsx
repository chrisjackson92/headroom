import type { Meta, StoryObj } from "@storybook/react-vite";
import { userEvent, within } from "storybook/test";

import { DisconnectDialog } from "./disconnect-dialog";

/** Confirmation before disconnecting. The stories open the dialog with a play function. */
const meta = {
  title: "Domain/DisconnectDialog",
  component: DisconnectDialog,
  args: {
    connectionId: "0193f1b2-7c4e-7a10-8000-0000000000c1",
    institutionName: "First Platypus Bank",
  },
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByRole("button", { name: /Disconnect/ }));
    // The dialog fades in; finding it (it waits) is enough to know it is open.
    await within(document.body).findByRole("dialog");
  },
} satisfies Meta<typeof DisconnectDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

export const KeepHistory: Story = {};

export const DeleteData: Story = {
  play: async ({ canvasElement }) => {
    await userEvent.click(within(canvasElement).getByRole("button", { name: /Disconnect/ }));
    await userEvent.click(
      await within(document.body).findByRole("radio", { name: "Also delete its data" }),
    );
  },
};

export const LongName: Story = {
  args: {
    institutionName:
      "The First National Cooperative Savings and Credit Union of Greater Springfield",
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
