import type { Meta, StoryObj } from "@storybook/react-vite";

import { RecoveryCodesDialog } from "./recovery-codes-dialog";

const CODES = [
  "k3f9a-82hd1",
  "p0x7c-q4m2z",
  "b8n1t-5vw6e",
  "r2y4u-j9s3l",
  "d6g0h-a7c5k",
  "m1z8q-x3f2b",
  "t5w9e-n4v0p",
  "h7j2s-l6u1y",
  "c3k8d-g5a9r",
  "f0b4x-z2m7q",
];

/** Recovery codes, shown once. Not dismissible by Escape or an outside click. */
const meta = {
  title: "Domain/RecoveryCodesDialog",
  component: RecoveryCodesDialog,
  args: { codes: CODES, onClose: () => undefined },
} satisfies Meta<typeof RecoveryCodesDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {};

export const FewCodes: Story = { args: { codes: CODES.slice(0, 2) } };

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
