import { describe, expect, it } from "vitest";

import {
  emailSchema,
  loginSchema,
  mfaCodeSchema,
  newPasswordSchema,
  normalizeCode,
  recoveryCodeSchema,
  registerSchema,
} from "./schemas";

function firstMessage(result: { success: boolean; error?: { issues: { message: string }[] } }) {
  return result.error?.issues[0]?.message;
}

describe("auth schemas", () => {
  it("email: required and well-formed, trimmed", () => {
    expect(firstMessage(emailSchema.safeParse(""))).toBe("Enter your email address");
    expect(firstMessage(emailSchema.safeParse("nope"))).toContain("correct format");
    expect(emailSchema.parse("  ada@example.com ")).toBe("ada@example.com");
  });

  it("password: 12 to 128 characters, no composition rules", () => {
    expect(firstMessage(newPasswordSchema.safeParse(""))).toBe("Enter a password");
    expect(firstMessage(newPasswordSchema.safeParse("short"))).toBe(
      "Password must be at least 12 characters",
    );
    expect(firstMessage(newPasswordSchema.safeParse("a".repeat(129)))).toBe(
      "Password must be 128 characters or fewer",
    );
    expect(newPasswordSchema.safeParse("aaaaaaaaaaaa").success).toBe(true);
    expect(newPasswordSchema.safeParse("a".repeat(128)).success).toBe(true);
  });

  it("login asks for both fields", () => {
    const result = loginSchema.safeParse({ email: "", password: "" });
    expect(result.success).toBe(false);
  });

  it("register limits the name to 80 characters and needs a time zone", () => {
    const base = {
      displayName: "Ada",
      email: "ada@example.com",
      password: "correct horse battery",
      timeZone: "America/New_York",
    };
    expect(registerSchema.safeParse(base).success).toBe(true);
    expect(registerSchema.safeParse({ ...base, displayName: "x".repeat(81) }).success).toBe(false);
    expect(registerSchema.safeParse({ ...base, timeZone: "" }).success).toBe(false);
  });

  it("mfa code: six digits, spaces ignored", () => {
    expect(mfaCodeSchema.safeParse({ code: "123 456" }).success).toBe(true);
    expect(mfaCodeSchema.safeParse({ code: "12345" }).success).toBe(false);
    expect(mfaCodeSchema.safeParse({ code: "12345a" }).success).toBe(false);
    expect(mfaCodeSchema.safeParse({ code: "" }).success).toBe(false);
    expect(normalizeCode(" 123 456 ")).toBe("123456");
  });

  it("recovery code is required", () => {
    expect(recoveryCodeSchema.safeParse({ recoveryCode: "  " }).success).toBe(false);
    expect(recoveryCodeSchema.safeParse({ recoveryCode: "abcde-12345" }).success).toBe(true);
  });
});
