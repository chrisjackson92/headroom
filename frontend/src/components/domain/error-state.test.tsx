import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";

import { GENERIC_LOAD_ERROR } from "@/lib/api/error-messages";
import { toApiError } from "@/lib/api/problem";
import { problem } from "@/test/msw-typed";

import { ErrorState } from "./error-state";

describe("ErrorState (BLU-006 §6, BLU-004 §8)", () => {
  it("5xx: generic message and traceId, never server detail", () => {
    const error = toApiError(
      500,
      problem(500, "internal_error", { detail: "NullReferenceException at Foo.Bar" }),
    );
    render(<ErrorState error={error} onRetry={vi.fn()} />);
    expect(screen.getByRole("alert")).toHaveTextContent(GENERIC_LOAD_ERROR);
    expect(screen.queryByText(/NullReference/)).not.toBeInTheDocument();
    expect(screen.getByTestId("error-state-reference")).toHaveTextContent(/^Reference: 00-/);
  });

  it("maps known codes to plain-language copy", () => {
    render(
      <ErrorState
        error={toApiError(502, problem(502, "provider_unavailable"))}
        onRetry={vi.fn()}
      />,
    );
    expect(screen.getByRole("alert")).toHaveTextContent(
      "Your bank is temporarily unavailable. Try again in a few minutes.",
    );
  });

  it("4xx shows no reference; network errors get the generic message", () => {
    const { rerender } = render(
      <ErrorState error={toApiError(404, problem(404, "not_found"))} onRetry={vi.fn()} />,
    );
    expect(screen.queryByTestId("error-state-reference")).not.toBeInTheDocument();
    rerender(<ErrorState error={new TypeError("Failed to fetch")} onRetry={vi.fn()} />);
    expect(screen.getByRole("alert")).toHaveTextContent(GENERIC_LOAD_ERROR);
  });

  it("Try again calls onRetry; busy while retrying", async () => {
    const onRetry = vi.fn();
    const { rerender } = render(<ErrorState error={null} onRetry={onRetry} />);
    await userEvent.click(screen.getByRole("button", { name: "Try again" }));
    expect(onRetry).toHaveBeenCalledTimes(1);
    rerender(<ErrorState error={null} onRetry={onRetry} isRetrying />);
    expect(screen.getByRole("button", { name: "Try again" })).toBeDisabled();
  });
});
