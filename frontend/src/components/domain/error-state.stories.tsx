import type { Meta, StoryObj } from "@storybook/react-vite";

import { toApiError } from "@/lib/api/problem";

import { ErrorState } from "./error-state";

const noop = () => undefined;
const TRACE = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";

/** Error state copy per code (BLU-004 §8, BLU-006 §5). */
const meta = {
  title: "Domain/ErrorState",
  component: ErrorState,
  args: { error: toApiError(500, { code: "internal_error", traceId: TRACE }), onRetry: noop },
} satisfies Meta<typeof ErrorState>;

export default meta;
type Story = StoryObj<typeof meta>;

export const ServerError: Story = {};

export const BankUnavailable: Story = {
  args: { error: toApiError(502, { code: "provider_unavailable", traceId: TRACE }) },
};

export const NetworkError: Story = { args: { error: new TypeError("Failed to fetch") } };

export const Retrying: Story = { args: { isRetrying: true } };

export const Dark: Story = { parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
