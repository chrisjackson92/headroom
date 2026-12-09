import { describe, expect, it } from "vitest";

import {
  formatMoney,
  formatMoneyCompact,
  formatPercent,
  MINUS_SIGN,
  MISSING_VALUE,
  spokenMoney,
} from "./money";

const M = MINUS_SIGN;

describe("formatMoney (BLU-006 §4)", () => {
  it.each([
    [1234.56, "$1,234.56"],
    [0, "$0.00"],
    [42.1, "$42.10"],
    [-42.1, `${M}$42.10`],
    [1_000_000, "$1,000,000.00"],
    [0.01, "$0.01"],
  ])("auto: %d → %s", (amount, expected) => {
    expect(formatMoney(amount)).toBe(expected);
  });

  it("always (transaction lists): plus for inflows, minus for outflows, none for zero", () => {
    expect(formatMoney(2310, { sign: "always" })).toBe("+$2,310.00");
    expect(formatMoney(-42.1, { sign: "always" })).toBe(`${M}$42.10`);
    expect(formatMoney(0, { sign: "always" })).toBe("$0.00");
  });

  it("never (balances): unsigned", () => {
    expect(formatMoney(-3481.22, { sign: "never" })).toBe("$3,481.22");
    expect(formatMoney(3481.22, { sign: "never" })).toBe("$3,481.22");
  });

  it("negative zero is shown as $0.00, not −$0.00", () => {
    expect(formatMoney(-0)).toBe("$0.00");
  });

  it("non-finite values never look like money", () => {
    expect(formatMoney(Number.NaN)).toBe(MISSING_VALUE);
    expect(formatMoney(Number.POSITIVE_INFINITY)).toBe(MISSING_VALUE);
  });
});

describe("formatMoneyCompact (axes, sparklines, stat-tile subtext)", () => {
  it.each([
    [1234, "$1.2k"],
    [31_000, "$31k"],
    [950, "$950"],
    [-1234, `${M}$1.2k`],
    [2_500_000, "$2.5M"],
  ])("%d → %s", (amount, expected) => {
    expect(formatMoneyCompact(amount)).toBe(expected);
  });

  it("handles non-finite input", () => {
    expect(formatMoneyCompact(Number.NaN)).toBe(MISSING_VALUE);
  });
});

describe("spokenMoney (accessible sign)", () => {
  it("speaks the sign as a word", () => {
    expect(spokenMoney(-42.1)).toBe("minus $42.10");
    expect(spokenMoney(2310, { sign: "always" })).toBe("plus $2,310.00");
    expect(spokenMoney(5)).toBe("$5.00");
    expect(spokenMoney(Number.NaN)).toBe("Not available");
  });
});

describe("formatPercent (BLU-006 §4)", () => {
  it.each([
    [62, "62%"],
    [4.5, "4.5%"],
    [10, "10%"],
    [9.9, "9.9%"],
    [0, "0%"],
    [100, "100%"],
    [-4.5, `${M}4.5%`],
  ])("%d → %s", (value, expected) => {
    expect(formatPercent(value)).toBe(expected);
  });

  it("handles non-finite input", () => {
    expect(formatPercent(Number.NaN)).toBe(MISSING_VALUE);
  });
});
