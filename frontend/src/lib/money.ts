/**
 * Money and percent DISPLAY formatting (BLU-006 §4, CON-001 §8, GOV-003 §16).
 *
 * Reading guide:
 * - `formatMoney(amount, { sign })` — full currency with cents: `$1,234.56`.
 * - `formatMoneyCompact(amount)`    — chart axes / sparklines / stat-tile subtext: `$1.2k`.
 * - `spokenMoney(amount, { sign })` — the same value for screen readers ("minus $42.10").
 * - `formatPercent(value)`          — whole numbers, one decimal below 10%.
 *
 * Design decisions:
 * - Formatting only. Nothing here adds, subtracts or rounds money: every total comes from the
 *   API (CON-001 §8). Signs are chosen with `Intl` `signDisplay`, not arithmetic.
 * - Negative values use the true minus sign U+2212 ("−$42.10", as in BLU-006 §4); plus signs
 *   appear only in transaction lists (`sign: "always"`). Balances use `sign: "never"` and carry
 *   their meaning in surrounding words ("Balance $3,481.22").
 * - Non-finite input renders an em dash: a broken value must never look like $0.00.
 *
 * @example
 * ```ts
 * formatMoney(-42.1);                       // "−$42.10"
 * formatMoney(2310, { sign: "always" });    // "+$2,310.00"
 * formatMoneyCompact(1234);                 // "$1.2k"
 * formatPercent(4.5);                       // "4.5%"
 * ```
 */

/**
 * - `auto`:   minus for negatives only (default).
 * - `always`: plus for inflows, minus for outflows, none for zero (transaction lists only).
 * - `never`:  unsigned (balances, where context words carry the meaning).
 */
export type MoneySign = "auto" | "always" | "never";

export interface MoneyFormatOptions {
  sign?: MoneySign;
}

export const MISSING_VALUE = "—";
export const MINUS_SIGN = "−";
const LOCALE = "en-US";
const CURRENCY = "USD";
/** Percent values below this show one decimal (BLU-006 §4). */
const PERCENT_DECIMAL_THRESHOLD = 10;

const SIGN_DISPLAY: Record<MoneySign, Intl.NumberFormatOptions["signDisplay"]> = {
  auto: "negative",
  always: "exceptZero",
  never: "never",
};

const fullFormatters = new Map<MoneySign, Intl.NumberFormat>();

function fullFormatter(sign: MoneySign): Intl.NumberFormat {
  let formatter = fullFormatters.get(sign);
  if (formatter === undefined) {
    formatter = new Intl.NumberFormat(LOCALE, {
      style: "currency",
      currency: CURRENCY,
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
      signDisplay: SIGN_DISPLAY[sign],
    });
    fullFormatters.set(sign, formatter);
  }
  return formatter;
}

const compactFormatter = new Intl.NumberFormat(LOCALE, {
  style: "currency",
  currency: CURRENCY,
  notation: "compact",
  maximumFractionDigits: 1,
  signDisplay: "negative",
});

/** Joins formatted parts, using U+2212 for the minus sign. */
function joinParts(parts: Intl.NumberFormatPart[]): string {
  return parts.map((p) => (p.type === "minusSign" ? MINUS_SIGN : p.value)).join("");
}

/** Full currency with cents: `$1,234.56`, `−$42.10`, `+$2,310.00` (BLU-006 §4). */
export function formatMoney(amount: number, options: MoneyFormatOptions = {}): string {
  if (!Number.isFinite(amount)) return MISSING_VALUE;
  return joinParts(fullFormatter(options.sign ?? "auto").formatToParts(amount));
}

/** Abbreviated for chart axes, sparklines and stat-tile subtext only: `$1.2k`, `$31k`. */
export function formatMoneyCompact(amount: number): string {
  if (!Number.isFinite(amount)) return MISSING_VALUE;
  return joinParts(compactFormatter.formatToParts(amount)).replace("K", "k");
}

/** Screen-reader text: "minus $42.10", "plus $2,310.00", "$0.00", or "Not available". */
export function spokenMoney(amount: number, options: MoneyFormatOptions = {}): string {
  const visible = formatMoney(amount, options);
  if (visible === MISSING_VALUE) return "Not available";
  if (visible.startsWith(MINUS_SIGN)) return `minus ${visible.slice(1)}`;
  if (visible.startsWith("+")) return `plus ${visible.slice(1)}`;
  return visible;
}

const percentWhole = new Intl.NumberFormat(LOCALE, { maximumFractionDigits: 0 });
const percentOneDecimal = new Intl.NumberFormat(LOCALE, {
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
});

/**
 * Percent from an API value in 0–100 (CON-001 §8): `62%`, `4.5%` (one decimal below 10%).
 */
export function formatPercent(value: number): string {
  if (!Number.isFinite(value)) return MISSING_VALUE;
  const small = value > -PERCENT_DECIMAL_THRESHOLD && value < PERCENT_DECIMAL_THRESHOLD;
  const formatter = small && value !== 0 ? percentOneDecimal : percentWhole;
  return `${joinParts(formatter.formatToParts(value))}%`;
}
