import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";

import { Skeleton } from "@/components/ui/skeleton";
import { toApiError } from "@/lib/api/problem";

import { type BoundaryQuery, DataBoundary } from "./data-boundary";
import { EmptyState } from "./empty-state";
import { MoneyText } from "./money-text";

interface Goal {
  name: string;
  saved: number;
}

const noop = () => undefined;

function q(overrides: Partial<BoundaryQuery<Goal[]>>): BoundaryQuery<Goal[]> {
  return {
    isPending: false,
    isError: false,
    error: null,
    data: undefined,
    refetch: noop,
    ...overrides,
  };
}

const GOALS: Goal[] = [
  { name: "Emergency fund", saved: 4200 },
  { name: "Vacation", saved: 850.5 },
];

function GoalsRegion({ query }: { query: BoundaryQuery<Goal[]> }) {
  return (
    <DataBoundary
      query={query}
      label="goals"
      skeletonDelayMs={0}
      skeleton={
        <div className="flex flex-col gap-2">
          <Skeleton className="h-6 w-64" />
          <Skeleton className="h-6 w-48" />
        </div>
      }
      empty={
        <EmptyState
          title="No goals yet"
          description="Create a goal to start saving toward something specific."
        />
      }
    >
      {(goals) => (
        <ul aria-label="Savings goals" className="flex flex-col gap-2">
          {goals.map((goal) => (
            <li key={goal.name} className="flex justify-between gap-4">
              <span>{goal.name}</span>
              <MoneyText amount={goal.saved} sign="never" />
            </li>
          ))}
        </ul>
      )}
    </DataBoundary>
  );
}

/** The four data states (BLU-004 §5.1, BLU-006 §6). */
const meta = {
  title: "Domain/DataBoundary",
  component: GoalsRegion,
  args: { query: q({ data: GOALS }) },
} satisfies Meta<typeof GoalsRegion>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getAllByRole("listitem")).toHaveLength(2);
  },
};

export const Loading: Story = {
  args: { query: q({ isPending: true }) },
  play: async ({ canvasElement }) => {
    await expect(await within(canvasElement).findByRole("status")).toHaveTextContent(
      "Loading goals…",
    );
  },
};

export const Empty: Story = { args: { query: q({ data: [] }) } };

export const ErrorState: Story = {
  args: {
    query: q({
      isError: true,
      error: toApiError(500, {
        code: "internal_error",
        traceId: "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
      }),
    }),
  },
  play: async ({ canvasElement }) => {
    await expect(within(canvasElement).getByRole("alert")).toBeInTheDocument();
  },
};

/** Edge: long names and many rows. */
export const LongContent: Story = {
  args: {
    query: q({
      data: Array.from({ length: 12 }, (_, i) => ({
        name: `Savings for upcoming expenses: car registration and insurance renewal #${String(i + 1)}`,
        saved: 123456.78,
      })),
    }),
  },
};

export const Dark: Story = { parameters: { theme: "dark" } };

export const DarkError: Story = { ...ErrorState, parameters: { theme: "dark" } };

export const Mobile: Story = { globals: { viewport: { value: "mobile1", isRotated: false } } };
