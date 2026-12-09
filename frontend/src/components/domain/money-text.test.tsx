import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { MINUS_SIGN } from "@/lib/money";

import { MoneyText } from "./money-text";

describe("MoneyText (BLU-006 §4)", () => {
  it("shows a true minus and is read as 'minus'", () => {
    render(<MoneyText amount={-42.1} />);
    const money = screen.getByTestId("money-text");
    expect(money).toHaveTextContent(`${MINUS_SIGN}$42.10`);
    expect(screen.getByText("minus $42.10")).toHaveClass("sr-only");
    expect(money).toHaveAttribute("value", "-42.1");
    expect(money).toHaveClass("tabular-nums");
  });

  it("signs inflows only when asked (transaction lists)", () => {
    render(<MoneyText amount={2310} sign="always" data-testid="inflow" />);
    expect(screen.getByTestId("inflow")).toHaveTextContent("+$2,310.00");
    expect(screen.getByText("plus $2,310.00")).toBeInTheDocument();
  });

  it("balances are unsigned", () => {
    render(<MoneyText amount={-3481.22} sign="never" />);
    expect(screen.getByTestId("money-text")).toHaveTextContent("$3,481.22");
    expect(screen.getByTestId("money-text")).not.toHaveTextContent(MINUS_SIGN);
  });

  it("a missing value is never shown as $0.00", () => {
    render(<MoneyText amount={Number.NaN} />);
    expect(screen.getByTestId("money-text")).toHaveTextContent("—");
    expect(screen.getByText("Not available")).toBeInTheDocument();
    expect(screen.getByTestId("money-text")).toHaveAttribute("value", "");
  });
});
