/**
 * IANA time zones for the registration and profile forms (CON-002 §1 `timeZone`).
 *
 * Design decisions:
 * - The list comes from the browser (`Intl.supportedValuesOf("timeZone")`), so no data is
 *   bundled. Browsers without it fall back to just the detected zone.
 * - The detected zone is always included: some browsers report "UTC" there but omit it from the
 *   list, and the user's own zone must never be missing from their own options.
 * - Validation is membership of this list; the server remains authoritative (422).
 *
 * @example
 * ```ts
 * const zones = listTimeZones();           // ["Africa/Abidjan", …]
 * const mine = detectTimeZone();           // "America/Chicago"
 * ```
 */
const FALLBACK_ZONE = "UTC";

/** The browser's current IANA zone, or "UTC" if it cannot say. */
export function detectTimeZone(): string {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone;
  } catch {
    return FALLBACK_ZONE;
  }
}

/** All zones the browser knows (sorted), always including `include`. */
export function listTimeZones(include: string = detectTimeZone()): string[] {
  let zones: string[] = [];
  try {
    zones = Intl.supportedValuesOf("timeZone");
  } catch {
    zones = []; // not supported (older browsers): fall back to the detected zone only
  }
  const all = new Set(zones);
  if (include.length > 0) all.add(include);
  return [...all].sort((a, b) => a.localeCompare(b));
}
