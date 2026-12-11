import { describe, expect, it } from "vitest";

import { DEFAULT_RETURN_TO, loginUrl, safeReturnTo } from "./return-to";

const ORIGIN = "https://headroom.example";
const safe = (raw: string | null | undefined, fallback?: string) =>
  safeReturnTo(raw, fallback, ORIGIN);

describe("safeReturnTo: accepts same-origin relative paths only (open-redirect defence)", () => {
  it.each([
    ["/dashboard", "/dashboard"],
    ["/budget/2026-12", "/budget/2026-12"],
    ["/transactions?accountId=1&search=a%20b", "/transactions?accountId=1&search=a%20b"],
    ["/reports?tab=trends#top", "/reports?tab=trends#top"],
    ["/settings/security", "/settings/security"],
  ])("keeps %s", (input, expected) => {
    expect(safe(input)).toBe(expected);
  });

  it.each([
    "https://evil.example/dashboard",
    "http://headroom.example/dashboard",
    "https://headroom.example/dashboard",
    "//evil.example/x",
    "///evil.example",
    "/\\evil.example",
    "\\\\evil.example",
    "/\\/evil.example",
    "javascript:alert(1)",
    "JaVaScRiPt:alert(1)",
    "data:text/html,<script>alert(1)</script>",
    "vbscript:x",
    "dashboard",
    "../dashboard",
    "/%0d%0a//evil.example".replace("%0d%0a", "\r\n"),
    "/\t/evil.example",
    "/\n/evil.example",
    " /dashboard",
    "/dash\u0000board",
    "mailto:a@b.c",
    "/" + "a".repeat(3000),
  ])("rejects %j", (input) => {
    expect(safe(input)).toBe(DEFAULT_RETURN_TO);
  });

  it.each([null, undefined, ""])("falls back for %j", (input) => {
    expect(safe(input)).toBe(DEFAULT_RETURN_TO);
  });

  it("uses the supplied fallback", () => {
    expect(safe("//evil.example", "/goals")).toBe("/goals");
  });

  it("never returns the sign-in or account-flow pages (no loops)", () => {
    for (const path of [
      "/login",
      "/login/mfa",
      "/register",
      "/forgot-password",
      "/reset-password",
      "/confirm-email",
    ]) {
      expect(safe(`${path}?returnTo=/x`)).toBe(DEFAULT_RETURN_TO);
    }
  });

  it("does not treat a path that merely starts with /login as a sign-in page", () => {
    expect(safe("/loginhelp")).toBe("/loginhelp");
  });

  it("normalises dot segments within the origin", () => {
    expect(safe("/a/../dashboard")).toBe("/dashboard");
  });

  it("uses the page origin by default", () => {
    expect(safeReturnTo("/goals")).toBe("/goals");
    expect(safeReturnTo(`${window.location.origin}/goals`)).toBe(DEFAULT_RETURN_TO);
  });
});

describe("loginUrl", () => {
  it("adds the current location as returnTo, encoded", () => {
    expect(loginUrl({ pathname: "/budget/2026-12", search: "?x=1" })).toBe(
      "/login?returnTo=%2Fbudget%2F2026-12%3Fx%3D1",
    );
  });

  it("adds a notice code", () => {
    expect(loginUrl({ pathname: "/goals", search: "" }, "session-ended")).toBe(
      "/login?returnTo=%2Fgoals&notice=session-ended",
    );
  });

  it("omits returnTo for the sign-in pages themselves", () => {
    expect(loginUrl({ pathname: "/login", search: "" })).toBe("/login");
  });
});
