/**
 * RFC 9457 Problem Details → `ApiError` (CON-001 §3, BLU-004 §3.3, GOV-004).
 *
 * Reading guide:
 * - `ApiError`        — the ONE error type thrown by `unwrap()` for any non-2xx response.
 * - `toApiError()`    — builds it from a status, the parsed body and headers. Never throws.
 * - `unwrap()`        — returns `data` from an openapi-fetch result or throws `ApiError`.
 *
 * Design decisions:
 * - Bodies are untrusted: every field is validated at runtime. A non-JSON or malformed body
 *   (proxy error page, empty 502) still yields a usable `ApiError` with a status-derived code.
 * - `detail` is kept for logging/forms but `isServerError` tells the UI to show a generic message
 *   and the `traceId` instead (BLU-004 §8: never render raw 5xx detail).
 */

/** 422 field errors keyed by camelCase JSON property path, e.g. `budgets[2].plannedAmount`. */
export type FieldErrors = Readonly<Record<string, readonly string[]>>;

/** Fallback `code` when the body is not Problem Details (CON-001 §3.2 status table). */
const CODE_BY_STATUS: Readonly<Record<number, string>> = {
  400: "bad_request",
  401: "unauthenticated",
  403: "forbidden",
  404: "not_found",
  409: "conflict",
  422: "validation_failed",
  429: "rate_limited",
};
const SERVER_ERROR_MIN = 500;
const CLIENT_ERROR_MIN = 400;
export const UNEXPECTED_CODE = "unexpected_response";
const SERVER_ERROR_CODE = "internal_error";

export interface ApiErrorInit {
  status: number;
  code: string;
  title?: string | undefined;
  detail?: string | undefined;
  traceId?: string | undefined;
  fieldErrors?: FieldErrors | undefined;
  retryAfterSeconds?: number | undefined;
}

/** A failed API call, normalised from Problem Details (CON-001 §3). */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly title: string | undefined;
  readonly detail: string | undefined;
  readonly traceId: string | undefined;
  readonly fieldErrors: FieldErrors;
  /** From `Retry-After` on 429 (CON-001 §6). */
  readonly retryAfterSeconds: number | undefined;

  constructor(init: ApiErrorInit) {
    super(`${String(init.status)} ${init.code}`);
    this.name = "ApiError";
    this.status = init.status;
    this.code = init.code;
    this.title = init.title;
    this.detail = init.detail;
    this.traceId = init.traceId;
    this.fieldErrors = init.fieldErrors ?? {};
    this.retryAfterSeconds = init.retryAfterSeconds;
  }

  /** 5xx: show a generic message plus `traceId`, never `detail` (BLU-004 §8). */
  get isServerError(): boolean {
    return this.status >= SERVER_ERROR_MIN;
  }

  /** 4xx: the request will fail again unchanged, so queries do not retry (BLU-004 §3.3). */
  get isClientError(): boolean {
    return this.status >= CLIENT_ERROR_MIN && this.status < SERVER_ERROR_MIN;
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function optionalString(value: unknown): string | undefined {
  return typeof value === "string" && value.length > 0 ? value : undefined;
}

function fallbackCode(status: number): string {
  if (status >= SERVER_ERROR_MIN) return SERVER_ERROR_CODE;
  return CODE_BY_STATUS[status] ?? UNEXPECTED_CODE;
}

/** Keeps only `string[]` entries from a Problem Details `errors` object. */
export function parseFieldErrors(value: unknown): FieldErrors {
  if (!isRecord(value)) return {};
  const result: Record<string, readonly string[]> = {};
  for (const [path, messages] of Object.entries(value)) {
    if (!Array.isArray(messages)) continue;
    const strings = messages.filter((m): m is string => typeof m === "string");
    if (strings.length > 0) result[path] = strings;
  }
  return result;
}

function parseRetryAfter(headers: Headers | undefined): number | undefined {
  const raw = headers?.get("Retry-After");
  if (raw === null || raw === undefined) return undefined;
  const seconds = Number.parseInt(raw, 10);
  return Number.isFinite(seconds) && seconds >= 0 ? seconds : undefined;
}

/**
 * Builds an `ApiError` from any error response. Never throws.
 *
 * @param status HTTP status
 * @param body   parsed JSON object, raw text, or nothing
 * @param headers response headers (for `Retry-After`)
 */
export function toApiError(status: number, body: unknown, headers?: Headers): ApiError {
  const problem = isRecord(body) ? body : {};
  return new ApiError({
    status,
    code: optionalString(problem.code) ?? fallbackCode(status),
    title: optionalString(problem.title),
    detail: optionalString(problem.detail),
    traceId: optionalString(problem.traceId),
    fieldErrors: parseFieldErrors(problem.errors),
    retryAfterSeconds: parseRetryAfter(headers),
  });
}

/** Shape of an openapi-fetch result (`{ data } | { error }` plus the raw response). */
export interface FetchResult<T> {
  data?: T;
  error?: unknown;
  response: Response;
}

/**
 * Returns the success payload or throws `ApiError` (BLU-004 §3.3).
 *
 * @example
 * ```ts
 * const me = unwrap(await api.GET("/api/auth/me"));
 * ```
 */
export function unwrap<T>(result: FetchResult<T>): T {
  const { response } = result;
  if (!response.ok) throw toApiError(response.status, result.error, response.headers);
  // 204 and other empty bodies: openapi-fetch returns `data: undefined` for them by design.
  return result.data as T;
}
