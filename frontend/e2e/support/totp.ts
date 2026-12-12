/**
 * RFC 6238 TOTP (HMAC-SHA1, 6 digits, 30 s step), the algorithm of the ASP.NET Identity authenticator
 * (CON-001 §2.3). Uses only `node:crypto`; no dependency. Covered by the RFC 6238 Appendix B vectors in
 * the first test of `auth.spec.ts`.
 */
import { createHmac } from "node:crypto";

const BASE32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

/** Decodes RFC 4648 base32, ignoring case, spaces and padding (the UI groups the key in fours). */
export function base32Decode(input: string): Buffer {
  const clean = input.toUpperCase().replace(/[\s=-]/g, "");
  let bits = 0;
  let value = 0;
  const bytes: number[] = [];
  for (const char of clean) {
    const index = BASE32.indexOf(char);
    if (index < 0) throw new Error("Not a base32 string");
    value = (value << 5) | index;
    bits += 5;
    if (bits >= 8) {
      bytes.push((value >>> (bits - 8)) & 0xff);
      bits -= 8;
    }
  }
  return Buffer.from(bytes);
}

/** Computes the TOTP for a raw key at `timeMs` (RFC 6238 §4, RFC 4226 dynamic truncation). */
export function totpFromKey(key: Buffer, timeMs: number, digits = 6, stepSeconds = 30): string {
  const counter = Math.floor(timeMs / 1000 / stepSeconds);
  const message = Buffer.alloc(8);
  message.writeBigUInt64BE(BigInt(counter));
  const hmac = createHmac("sha1", key).update(message).digest();
  const offset = (hmac.at(-1) ?? 0) & 0x0f;
  const binary =
    ((hmac.readUInt8(offset) & 0x7f) << 24) |
    (hmac.readUInt8(offset + 1) << 16) |
    (hmac.readUInt8(offset + 2) << 8) |
    hmac.readUInt8(offset + 3);
  return String(binary % 10 ** digits).padStart(digits, "0");
}

/** The current code for a base32 shared key as shown by the setup screen. */
export function totp(sharedKey: string, timeMs: number = Date.now()): string {
  return totpFromKey(base32Decode(sharedKey), timeMs);
}

/**
 * A code `steps` 30-second windows away from now. The API consumes each accepted code (replay protection in
 * UserAccounts), so the code used to enrol cannot also sign in; the Identity tolerance of +/-2 windows lets a test
 * use a neighbouring window's code immediately instead of sleeping. Use a distinct `steps` for each use.
 */
export function totpAtOffset(
  sharedKey: string,
  steps: number,
  timeMs: number = Date.now(),
): string {
  return totp(sharedKey, timeMs + steps * 30_000);
}
