/**
 * Tracks how long the server session has been idle (CON-001 §2.1: 30 minutes, sliding) and
 * reports the time left once it is inside the warning window.
 *
 * **Design decisions:**
 * - "Activity" is server contact (`API_ACTIVITY_EVENT`, fired after every non-401 response),
 *   not mouse or keyboard use, because the server's clock only moves on requests. Typing in a
 *   long form does not keep the session alive, and the warning says so truthfully.
 * - Based on timestamps, so a throttled or sleeping tab expires on time; a `visibilitychange`
 *   check re-evaluates the moment the tab is shown again.
 * - `onExpire` fires once.
 *
 * Used by: `IdleTimeoutDialog`.
 *
 * @example
 * ```tsx
 * const { remainingMs, isWarning } = useIdleTimeout({ idleMs, warnBeforeMs, onExpire });
 * ```
 */
import { useEffect, useRef, useState } from "react";

import { API_ACTIVITY_EVENT } from "@/lib/api/client";

const TICK_MS = 1000;

export interface IdleTimeoutOptions {
  idleMs: number;
  warnBeforeMs: number;
  onExpire: () => void;
}

export interface IdleTimeoutState {
  remainingMs: number;
  isWarning: boolean;
}

export function useIdleTimeout({
  idleMs,
  warnBeforeMs,
  onExpire,
}: IdleTimeoutOptions): IdleTimeoutState {
  const [remainingMs, setRemainingMs] = useState(idleMs);
  const lastContact = useRef(0);
  const expired = useRef(false);
  const onExpireRef = useRef(onExpire);

  useEffect(() => {
    onExpireRef.current = onExpire;
  }, [onExpire]);

  useEffect(() => {
    lastContact.current = Date.now();
    expired.current = false;

    const evaluate = () => {
      const left = idleMs - (Date.now() - lastContact.current);
      if (left <= 0) {
        if (!expired.current) {
          expired.current = true;
          onExpireRef.current();
        }
        setRemainingMs(0);
        return;
      }
      // Only re-render when the value can matter: always inside the warning window, otherwise
      // when we just left it.
      setRemainingMs((previous) =>
        left <= warnBeforeMs || previous <= warnBeforeMs ? left : idleMs,
      );
    };
    const touch = () => {
      lastContact.current = Date.now();
      evaluate();
    };
    const onVisible = () => {
      if (document.visibilityState === "visible") evaluate();
    };

    window.addEventListener(API_ACTIVITY_EVENT, touch);
    document.addEventListener("visibilitychange", onVisible);
    const timer = window.setInterval(evaluate, TICK_MS);
    return () => {
      window.removeEventListener(API_ACTIVITY_EVENT, touch);
      document.removeEventListener("visibilitychange", onVisible);
      window.clearInterval(timer);
    };
  }, [idleMs, warnBeforeMs]);

  return { remainingMs, isWarning: remainingMs <= warnBeforeMs };
}
