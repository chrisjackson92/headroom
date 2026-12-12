import { describe, expect, it } from "vitest";

import { fixtureConnection } from "@/test/fixtures";

import { connectionNeedingAction, isStale, latestSync, summarizeSync } from "./connections";

const NOW = Date.parse("2026-12-10T16:00:00Z");
const TZ = "UTC";

describe("isStale", () => {
  it("is true past 24 hours, for null and for garbage", () => {
    expect(isStale("2026-12-09T10:00:00Z", NOW)).toBe(true);
    expect(isStale("2026-12-10T10:00:00Z", NOW)).toBe(false);
    expect(isStale(null, NOW)).toBe(true);
    expect(isStale("nope", NOW)).toBe(true);
  });
});

describe("connectionNeedingAction and latestSync", () => {
  it("prefers reauth over error and ignores healthy ones", () => {
    const error = fixtureConnection({ id: "e", status: "error" });
    const reauth = fixtureConnection({ id: "r", status: "reauthRequired" });
    expect(connectionNeedingAction([error, reauth])?.id).toBe("r");
    expect(connectionNeedingAction([fixtureConnection()])).toBeNull();
  });

  it("takes the newest sync of active connections only", () => {
    const list = [
      fixtureConnection({ lastSyncedAt: "2026-12-10T09:00:00Z" }),
      fixtureConnection({ lastSyncedAt: "2026-12-10T12:00:00Z" }),
      fixtureConnection({ status: "error", lastSyncedAt: "2026-12-10T15:00:00Z" }),
    ];
    expect(latestSync(list)).toBe("2026-12-10T12:00:00Z");
    expect(latestSync([])).toBeNull();
  });
});

describe("summarizeSync", () => {
  const base = { nowMs: NOW, timeZone: TZ, isSyncing: false };

  it("says nothing without live connections", () => {
    expect(summarizeSync({ ...base, connections: [] }).kind).toBe("none");
    expect(
      summarizeSync({ ...base, connections: [fixtureConnection({ status: "disconnected" })] }).kind,
    ).toBe("none");
  });

  it("asks to reconnect first, naming the institution", () => {
    const summary = summarizeSync({
      ...base,
      isSyncing: true,
      connections: [fixtureConnection({ status: "reauthRequired", institutionName: "Bank A" })],
    });
    expect(summary).toMatchObject({ kind: "reconnect", text: "Reconnect Bank A" });
  });

  it("reports syncing while a sync runs or a first import is pending", () => {
    expect(
      summarizeSync({ ...base, isSyncing: true, connections: [fixtureConnection()] }).kind,
    ).toBe("syncing");
    expect(
      summarizeSync({ ...base, connections: [fixtureConnection({ lastSyncedAt: null })] }).kind,
    ).toBe("syncing");
  });

  it("reports the last sync in the user's time zone, or stale data", () => {
    const fresh = summarizeSync({ ...base, connections: [fixtureConnection()] });
    expect(fresh).toEqual({ kind: "synced", text: "Synced Dec 10, 2026, 3:04 PM" });
    const old = summarizeSync({
      ...base,
      connections: [fixtureConnection({ lastSyncedAt: "2026-12-07T09:00:00Z" })],
    });
    expect(old).toEqual({ kind: "stale", text: "Your data is from Dec 7, 2026, 9:00 AM" });
  });
});
