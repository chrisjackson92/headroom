import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useCountdown } from "./use-countdown";

beforeEach(() => {
  vi.useFakeTimers();
});
afterEach(() => {
  vi.useRealTimers();
});

describe("useCountdown", () => {
  it("is idle until started", () => {
    const { result } = renderHook(() => useCountdown());
    expect(result.current).toMatchObject({ remainingSeconds: 0, isRunning: false });
  });

  it("counts down in whole seconds and stops at zero", () => {
    const { result } = renderHook(() => useCountdown());
    act(() => {
      result.current.start(3);
    });
    expect(result.current).toMatchObject({ remainingSeconds: 3, isRunning: true });
    act(() => {
      vi.advanceTimersByTime(1000);
    });
    expect(result.current.remainingSeconds).toBe(2);
    act(() => {
      vi.advanceTimersByTime(2000);
    });
    expect(result.current).toMatchObject({ remainingSeconds: 0, isRunning: false });
  });

  it("stop() ends it early; a zero window never starts", () => {
    const { result } = renderHook(() => useCountdown());
    act(() => {
      result.current.start(30);
    });
    act(() => {
      result.current.stop();
    });
    expect(result.current.isRunning).toBe(false);
    act(() => {
      result.current.start(0);
    });
    expect(result.current.isRunning).toBe(false);
  });
});
