import type { Meta, StoryObj } from "@storybook/react-vite";

import { TimeZoneField } from "./time-zone-field";

/** A searchable IANA time zone input (native datalist). */
const meta = {
  title: "Domain/TimeZoneField",
  component: TimeZoneField,
  args: { name: "timeZone", defaultValue: "America/Chicago" },
} satisfies Meta<typeof TimeZoneField>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const Empty: Story = { args: { defaultValue: "" } };

export const WithError: Story = {
  args: { defaultValue: "Mars/Olympus", error: "Choose a time zone from the list" },
};

export const FewZones: Story = { args: { zones: ["America/Chicago", "Europe/London"] } };

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
