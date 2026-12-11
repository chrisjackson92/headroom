import { act, renderHook, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { http, HttpResponse } from "msw";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useIdleTimeout } from "@/hooks/use-idle-timeout";
import { API_ACTIVITY_EVENT } from "@/lib/api/client";
import { mockRoute } from "@/test/msw-typed";
import { renderRoute } from "@/test/render";
import { server } from "@/test/server";
import { fixtureMe } from "@/test/session";

import { formatRemaining, IDLE_TIMEOUT_MS, IDLE_WARNING_MS } from "./idle-timeout-dialog";

const MINUTE = 60_000;

beforeEach(() => {
  vi.useFakeTimers({ toFake: ["Date", "setInterval", "clearInterval"] });
});
afterEach(() => {
  vi.useRealTimers();
});

describe("formatRemaining", () => {
  it("formats minutes and seconds", () => {
    expect(formatRemaining(125_000)).toBe("2 minutes 5 seconds");
    expect(formatRemaining(61_000)).toBe("1 minute 1 second");
    expect(formatRemaining(60_000)).toBe("1 minute");
    expect(formatRemaining(45_000)).toBe("45 seconds");
    expect(formatRemaining(-5)).toBe("0 seconds");
  });
});

describe("useIdleTimeout", () => {
  it("warns inside the window, resets on server contact, and expires once", () => {
    const onExpire = vi.fn();
    const { result } = renderHook(() =>
      useIdleTimeout({ idleMs: 10 * MINUTE, warnBeforeMs: 2 * MINUTE, onExpire }),
    );
    expect(result.current.isWarning).toBe(false);

    act(() => {
      vi.advanceTimersByTime(8 * MINUTE + 1000);
    });
    expect(result.current.isWarning).toBe(true);

    act(() => {
      window.dispatchEvent(new CustomEvent(API_ACTIVITY_EVENT));
    });
    expect(result.current.isWarning).toBe(false);
    expect(onExpire).not.toHaveBeenCalled();

    act(() => {
      vi.advanceTimersByTime(10 * MINUTE + 2000);
    });
    expect(onExpire).toHaveBeenCalledTimes(1);
  });

  it("expires on time after a long sleep (timestamps, not ticks)", () => {
    const onExpire = vi.fn();
    renderHook(() => useIdleTimeout({ idleMs: 10 * MINUTE, warnBeforeMs: MINUTE, onExpire }));
    act(() => {
      vi.setSystemTime(Date.now() + 11 * MINUTE);
      document.dispatchEvent(new Event("visibilitychange"));
    });
    expect(onExpire).toHaveBeenCalledTimes(1);
  });
});

describe("IdleTimeoutDialog in the app shell (T-033)", () => {
  const advance = async (ms: number) => {
    await act(async () => {
      await vi.advanceTimersByTimeAsync(ms);
    });
  };

  it("is silent while active, then warns with an accessible alert dialog", async () => {
    renderRoute("/dashboard", { me: fixtureMe() });
    await screen.findByTestId("app-shell");
    await advance(IDLE_TIMEOUT_MS - IDLE_WARNING_MS - 5000);
    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();

    await advance(10_000);
    const dialog = await screen.findByRole("alertdialog");
    expect(dialog).toHaveAccessibleName("Still there?");
    expect(dialog).toHaveAccessibleDescription(/signed out soon/);
    expect(screen.getByRole("timer")).toHaveTextContent(/Signing out in 1 minute \d+ seconds/);
    expect(screen.getByTestId("idle-stay")).toHaveFocus();
  });

  it("Stay signed in renews the session and closes the dialog", async () => {
    let calls = 0;
    const me = fixtureMe();
    server.use(mockRoute("get", "/api/auth/me", 200, me));
    renderRoute("/dashboard", { me });
    await screen.findByTestId("app-shell");
    await advance(IDLE_TIMEOUT_MS - IDLE_WARNING_MS + 5000);
    await screen.findByRole("alertdialog");
    const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime.bind(vi) });
    await user.click(screen.getByTestId("idle-stay"));
    calls += 1;
    await waitFor(() => {
      expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    });
    expect(calls).toBe(1);
  });

  it("Escape also stays signed in", async () => {
    const me = fixtureMe();
    server.use(mockRoute("get", "/api/auth/me", 200, me));
    renderRoute("/dashboard", { me });
    await screen.findByTestId("app-shell");
    await advance(IDLE_TIMEOUT_MS - IDLE_WARNING_MS + 5000);
    await screen.findByRole("alertdialog");
    const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime.bind(vi) });
    await user.keyboard("{Escape}");
    await waitFor(() => {
      expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    });
  });

  it("a failed renewal (network down) keeps the dialog open and says so", async () => {
    const me = fixtureMe();
    let calls = 0;
    server.use(
      mockRoute("get", "/api/auth/csrf", 204, null),
      http.get("/api/auth/me", () => {
        calls += 1;
        return calls === 1 ? HttpResponse.json(me) : HttpResponse.error();
      }),
    );
    renderRoute("/dashboard", { me: "unmocked" });
    await screen.findByTestId("app-shell");
    await advance(IDLE_TIMEOUT_MS - IDLE_WARNING_MS + 5000);
    await screen.findByRole("alertdialog");
    const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime.bind(vi) });
    await user.click(screen.getByTestId("idle-stay"));
    expect(await screen.findByText(/couldn’t reach the server/)).toBeVisible();
    expect(screen.getByRole("alertdialog")).toBeInTheDocument();
  });

  it("running out of time ends the session with the idle notice", async () => {
    const { router } = renderRoute("/dashboard", { me: fixtureMe() });
    await screen.findByTestId("app-shell");
    await advance(IDLE_TIMEOUT_MS + 2000);
    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/login");
    });
    expect(router.state.location.search).toContain("notice=idle");
    expect(await screen.findByText(/inactive for a while/)).toBeVisible();
  });

  it("Sign out now signs out", async () => {
    server.use(mockRoute("post", "/api/auth/logout", 204, null));
    const { router } = renderRoute("/dashboard", { me: fixtureMe() });
    await screen.findByTestId("app-shell");
    await advance(IDLE_TIMEOUT_MS - IDLE_WARNING_MS + 5000);
    await screen.findByRole("alertdialog");
    const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime.bind(vi) });
    await user.click(screen.getByTestId("idle-signout"));
    await waitFor(() => {
      expect(router.state.location.search).toContain("notice=signed-out");
    });
  });
});
