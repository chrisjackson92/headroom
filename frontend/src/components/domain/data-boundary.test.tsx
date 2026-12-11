import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";

import { toApiError } from "@/lib/api/problem";
import { problem } from "@/test/msw-typed";

import { type BoundaryQuery, DataBoundary, SKELETON_DELAY_MS } from "./data-boundary";
import { EmptyState } from "./empty-state";

function query<T>(overrides: Partial<BoundaryQuery<T>>): BoundaryQuery<T> {
  return {
    isPending: false,
    isError: false,
    error: null,
    data: undefined,
    refetch: vi.fn(),
    ...overrides,
  };
}

function renderBoundary(q: BoundaryQuery<string[]>) {
  return render(
    <DataBoundary
      query={q}
      label="goals"
      skeleton={<div data-testid="goals-skeleton-shape" />}
      empty={<EmptyState title="No goals yet" />}
      data-testid="goals"
    >
      {(goals) => (
        <ul>
          {goals.map((g) => (
            <li key={g}>{g}</li>
          ))}
        </ul>
      )}
    </DataBoundary>,
  );
}

afterEach(() => {
  vi.useRealTimers();
});

describe("DataBoundary: the four states (BLU-004 §5.1, BLU-006 §6)", () => {
  it("loading: aria-busy at once, skeleton only after 300 ms", () => {
    vi.useFakeTimers();
    renderBoundary(query({ isPending: true }));
    expect(screen.getByTestId("goals-loading")).toHaveAttribute("aria-busy", "true");
    expect(screen.queryByTestId("goals-skeleton")).not.toBeInTheDocument();

    act(() => {
      vi.advanceTimersByTime(SKELETON_DELAY_MS);
    });
    expect(screen.getByRole("status")).toHaveTextContent("Loading goals…");
    expect(screen.getByTestId("goals-skeleton-shape")).toBeInTheDocument();
  });

  it("error: message and Try again → refetch", async () => {
    const refetch = vi.fn();
    renderBoundary(
      query({ isError: true, error: toApiError(500, problem(500, "internal_error")), refetch }),
    );
    expect(screen.getByTestId("goals-error")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Try again" }));
    expect(refetch).toHaveBeenCalledTimes(1);
  });

  it("empty: shows the empty content", () => {
    renderBoundary(query({ data: [] }));
    expect(screen.getByTestId("goals-empty")).toHaveTextContent("No goals yet");
  });

  it("content: renders children with the data", () => {
    renderBoundary(query({ data: ["Emergency fund", "Vacation"] }));
    expect(screen.getByTestId("goals-content")).toBeInTheDocument();
    expect(screen.getAllByRole("listitem")).toHaveLength(2);
  });

  it("custom isEmpty and default test id", () => {
    render(
      <DataBoundary
        query={query({ data: { items: [] as string[] } })}
        label="items"
        skeleton={null}
        empty={<p>None</p>}
        isEmpty={(d) => d.items.length === 0}
      >
        {() => <p>Has items</p>}
      </DataBoundary>,
    );
    expect(screen.getByTestId("data-boundary-empty")).toHaveTextContent("None");
  });

  it("no data and no error is treated as an error, never a blank region", () => {
    renderBoundary(query({}));
    expect(screen.getByTestId("goals-error")).toBeInTheDocument();
  });
});
