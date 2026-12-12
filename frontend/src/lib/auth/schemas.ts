/**
 * Client-side form schemas for the identity flows (BLU-004 §5.2). They give fast feedback only:
 * the server's 422 is authoritative and is mapped onto the same fields (BLU-006 §7 rule 4).
 *
 * Messages follow GOV.UK wording: say what is wrong and how to fix it (BLU-006 §5).
 *
 * Password rules mirror CON-001 §2.5: 12 to 128 characters, no composition rules. The breached
 * password check happens on the server.
 *
 * @example
 * ```ts
 * useForm({ resolver: zodResolver(loginSchema) });
 * ```
 */
import { z } from "zod";

import { listTimeZones } from "@/lib/time-zones";

export const PASSWORD_MIN = 12;
export const PASSWORD_MAX = 128;
export const DISPLAY_NAME_MAX = 80;
export const MFA_CODE_LENGTH = 6;

export const PASSWORD_HINT = `Use at least ${String(PASSWORD_MIN)} characters. Three or four random words work well. We check it against known data breaches.`;

const isEmail = (value: string) => z.email().safeParse(value).success;

/** Trimmed, required, well-formed email address. */
export const emailSchema = z
  .string()
  .trim()
  .min(1, "Enter your email address")
  .refine(isEmail, "Enter an email address in the correct format, like name@example.com");

/** A new password: length only (NIST SP 800-63B, CON-001 §2.5). */
export const newPasswordSchema = z
  .string()
  .min(1, "Enter a password")
  .min(PASSWORD_MIN, `Password must be at least ${String(PASSWORD_MIN)} characters`)
  .max(PASSWORD_MAX, `Password must be ${String(PASSWORD_MAX)} characters or fewer`);

export const loginSchema = z.object({
  email: emailSchema,
  password: z.string().min(1, "Enter your password"),
});

/** A time zone from the browser's IANA list (the server validates again). */
export const timeZoneSchema = z
  .string()
  .min(1, "Choose your time zone")
  .refine(
    (value) => listTimeZones().includes(value),
    "Choose a time zone from the list, for example America/Chicago",
  );

export const registerSchema = z.object({
  displayName: z
    .string()
    .trim()
    .min(1, "Enter your name")
    .max(DISPLAY_NAME_MAX, `Name must be ${String(DISPLAY_NAME_MAX)} characters or fewer`),
  email: emailSchema,
  password: newPasswordSchema,
  timeZone: timeZoneSchema,
});

export const emailOnlySchema = z.object({ email: emailSchema });

export const resetPasswordSchema = z.object({ newPassword: newPasswordSchema });

/** Removes the spaces authenticator apps show in "123 456". Send this form, not the raw input. */
export function normalizeCode(value: string): string {
  return value.replace(/\s+/g, "");
}

const CODE_PATTERN = new RegExp(`^\\d{${String(MFA_CODE_LENGTH)}}$`);

/** Authenticator code: six digits, spaces allowed. */
export const mfaCodeSchema = z.object({
  code: z
    .string()
    .min(1, "Enter the 6-digit code from your authenticator app")
    .refine((value) => CODE_PATTERN.test(normalizeCode(value)), "The code must be 6 digits"),
});

export const recoveryCodeSchema = z.object({
  recoveryCode: z.string().trim().min(1, "Enter one of your recovery codes"),
});
