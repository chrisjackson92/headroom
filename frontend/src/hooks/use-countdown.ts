/**
 * A whole-second countdown, used to disable a form until a `Retry-After` window ends
 * (CON-001 §6) and to show the idle-timeout warning's remaining time.
 *
 * Design decisions:
 * - Based on a deadline timestamp, not on counting ticks, so a throttled background tab still
 *   ends on time.
 * - Ticks once a second only while running; nothing is scheduled when idle.
 *
 * @example
 * ```tsx
 * const wait = useCountdown();
 * wait.start(error.retryAfterSeconds);
 * <Button disabled={wait.isRunning}>Sign in</Button>
 * ```
 */
import { useCallback, useEffect, useState } from "react";

const TICK_MS = 1000;
const MS_PER_SECOND = 1000;

export interface Countdown {
  /** Whole seconds left (rounded up); 0 when stopped. */
  remainingSeconds: number;
  isRunning: boolean;
  start: (seconds: number) => void;
  stop: () => void;
}

export function useCountdown(): Countdown {
  const [deadline, setDeadline] = useState<number | null>(null);
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    if (deadline === null) return undefined;
    const timer = window.setInterval(() => {
      const current = Date.now();
      setNow(current);
      if (current >= deadline) setDeadline(null);
    }, TICK_MS);
    return () => {
      window.clearInterval(timer);
    };
  }, [deadline]);

  const start = useCallback((seconds: number) => {
    const current = Date.now();
    setNow(current);
    setDeadline(seconds > 0 ? current + seconds * MS_PER_SECOND : null);
  }, []);
  const stop = useCallback(() => {
    setDeadline(null);
  }, []);

  const remainingSeconds =
    deadline === null ? 0 : Math.max(0, Math.ceil((deadline - now) / MS_PER_SECOND));
  return { remainingSeconds, isRunning: deadline !== null, start, stop };
}
