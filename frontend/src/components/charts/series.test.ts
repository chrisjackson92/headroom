import { describe, expect, it } from "vitest";

import { CATEGORY_ROWS, CATEGORY_SERIES, formatSeriesMoney } from "./chart-fixtures";
import {
  describeRow,
  rowTitle,
  seriesColor,
  seriesSlot,
  toRechartsData,
  visibleSeries,
} from "./series";

describe("series colour assignment (BLU-004 §7.2: colour follows the entity)", () => {
  it("assigns slots in the API's order and the muted series is neutral grey", () => {
    expect(seriesColor(CATEGORY_SERIES, "housing")).toBe("var(--chart-1)");
    expect(seriesColor(CATEGORY_SERIES, "food")).toBe("var(--chart-2)");
    expect(seriesColor(CATEGORY_SERIES, "transport")).toBe("var(--chart-3)");
    expect(seriesColor(CATEGORY_SERIES, "other")).toBe("var(--chart-deemphasis)");
  });

  it("hiding a series never repaints the others (colours come from the full list)", () => {
    const before = CATEGORY_SERIES.map((s) => seriesColor(CATEGORY_SERIES, s.key));
    const remaining = visibleSeries(CATEGORY_SERIES, new Set(["food"]));
    expect(remaining.map((s) => s.key)).toEqual(["housing", "transport", "other"]);
    const after = remaining.map((s) => seriesColor(CATEGORY_SERIES, s.key));
    expect(after).toEqual([before[0], before[2], before[3]]);
  });

  it("a muted series does not shift the slots of series after it", () => {
    const series = [
      { key: "a", label: "A" },
      { key: "m", label: "M", tone: "muted" as const },
      { key: "b", label: "B" },
    ];
    expect(seriesSlot(series, "b")).toBe(1);
    expect(seriesColor(series, "b")).toBe("var(--chart-2)");
  });

  it("never cycles: the ninth slot series falls back to grey", () => {
    const nine = Array.from({ length: 9 }, (_, i) => ({
      key: `s${String(i)}`,
      label: `S${String(i)}`,
    }));
    expect(seriesColor(nine, "s7")).toBe("var(--chart-8)");
    expect(seriesColor(nine, "s8")).toBe("var(--chart-deemphasis)");
  });

  it("an ink series (net line) is primary ink", () => {
    const series = [{ key: "net", label: "Net", tone: "ink" as const }];
    expect(seriesColor(series, "net")).toBe("var(--text-primary)");
  });
});

describe("row helpers", () => {
  const row = CATEGORY_ROWS[0];
  if (row === undefined) throw new Error("fixture missing");

  it("titles rows with the full label when present", () => {
    expect(rowTitle(row)).toBe("Jan 2026");
    expect(rowTitle({ id: "x", label: "X", values: {} })).toBe("X");
  });

  it("flattens rows for the plotting library", () => {
    expect(toRechartsData([row])[0]).toMatchObject({ __id: row.id, __label: "Jan", housing: 1800 });
  });

  it("describes a row for the live region, with 'no data' for gaps", () => {
    const text = describeRow(
      { ...row, values: { housing: 1800 } },
      CATEGORY_SERIES.slice(0, 2),
      formatSeriesMoney,
    );
    expect(text).toBe("Jan 2026: Housing $1,800.00, Food no data");
  });
});
