---
id: CON-001
title: "Transport Contract — How the Headroom Frontend and Backend Communicate"
type: reference
status: APPROVED
owner: architect
agents: [developer, tester]
tags: [architecture, contract, api, transport, cors, error-handling, security, auth]
related: [BLU-003, BLU-004, CON-002, GOV-004, GOV-008, BLU-002]
created: 2026-12-09
updated: 2026-12-12
version: 1.0.3
---

> **BLUF:**
> - **Origin and auth:** in production the SPA and API are served from **one origin**. Auth uses an ASP.NET Core Identity **HttpOnly, `SameSite=Strict` session cookie** plus an antiforgery header, not JWTs in the browser.
> - **Errors:** every error is RFC 9457 Problem Details with a stable machine-readable `code`.
> - **Login protection:** 5 failed attempts trigger a progressive lockout (15 min → 30 min → 1 h → 24 h); auth endpoints are rate-limited per IP; every attempt is audited.
>
> Both sides implement this contract exactly. Any deviation is a contract violation: file an `EVO-`, do not self-fix.

# Transport Contract

> **APPROVED by the Human on 2026-12-09** (including the 30-minute idle / 12-hour absolute session lifetime).

> **"The wire protocol is nobody's opinion. It's the agreement."**

---

## 1. Service Endpoints

| Service | Local | Production |
|:--------|:------|:-----------|
| SPA (Vite dev server) | `http://localhost:5173` | Served by the API container at `/` |
| API | `http://localhost:5080` (proxied by Vite at `http://localhost:5173/api`) | `https://<containerapp-host>/api` (custom domain after GOV-008 I-5) |
| PostgreSQL | `localhost:5432` (Docker Compose) | Azure Flexible Server (private to the app via firewall) |
| Mail (dev) | Mailpit UI `http://localhost:8025`, SMTP `:1025` | Azure Communication Services Email |

**Same-origin rule:** the browser only ever talks to one origin. In dev the Vite proxy forwards `/api/*` to `:5080`; in prod ASP.NET Core serves the SPA's static files with a fallback to `index.html` for client routes. **There is no CORS policy in production.**

---

## 2. Authentication

### 2.1 Session Strategy

| Property | Value |
|:---------|:------|
| Mechanism | ASP.NET Core Identity cookie authentication (`SignInManager`) |
| Cookie name | `__Host-hr_session` (`__Host-` prefix: Secure, Path=/, no Domain) |
| Cookie flags | `HttpOnly; Secure; SameSite=Strict; Path=/` |
| Idle timeout | **30 minutes**, sliding |
| Absolute lifetime | **12 hours** from sign-in (enforced by an `auth_time` claim check in `OnValidatePrincipal`) |
| Server-side revocation | Identity `SecurityStamp` validated every 5 minutes. Password change, MFA change, or "sign out everywhere" invalidates all sessions |
| Local dev | Same cookie name and flags over `http://localhost` (browsers treat localhost as a secure context) |

**Why cookies, not JWT:** the browser never holds a token JavaScript can read (XSS cannot steal the session), revocation is immediate, and same-origin makes `SameSite=Strict` possible.

### 2.2 CSRF Protection

- **Primary:** `SameSite=Strict`.
- **Defense in depth:** ASP.NET Core Antiforgery.
  - `GET /api/auth/csrf` sets a JS-readable cookie `XSRF-TOKEN` (`Secure; SameSite=Strict`, not HttpOnly).
  - The SPA sends its value in the **`X-XSRF-TOKEN`** header on every non-GET request.
  - The API validates it on all unsafe methods except `POST /api/webhooks/*`, which use provider signature verification instead.

### 2.3 Sign-in Flow (including MFA)

```
POST /api/auth/login        { email, password }
  → 200 { "status": "signedIn", "user": MeDto }
  → 200 { "status": "mfaRequired" }               (Identity two-factor cookie set; 5-minute window)
  → 401 Problem code=invalid_credentials            (wrong password, unknown user, AND locked out; deliberately identical)
  → 403 Problem code=email_unconfirmed              (only after a correct password)
  → 429 Problem code=rate_limited                   (per-IP limiter, §6)

POST /api/auth/login/mfa    { code } | { recoveryCode }
  → 200 { "status": "signedIn", "user": MeDto }
  → 401 Problem code=invalid_credentials            (failed codes count toward lockout)

POST /api/auth/demo         {}  → 200 { "status": "signedIn", "user": MeDto }   (demo user; no password, no MFA)
POST /api/auth/logout       {}  → 204
GET  /api/auth/me               → 200 MeDto | 401
```

TOTP follows RFC 6238 (Identity authenticator): 6 digits, 30-second step, ±2 step tolerance (the ASP.NET Identity authenticator default; EVO-006 item 3). Ten single-use recovery codes are generated at enrollment. **MFA is mandatory** before a user can create a `production` connection (PRJ-001 §5.1).

### 2.4 Account Lockout Policy (Human-approved 2026-12-09)

| Rule | Value |
|:-----|:------|
| Threshold | **5** consecutive failed attempts (password **or** TOTP/recovery code) |
| 1st lockout within 24 h | **15 minutes** |
| 2nd | **30 minutes** |
| 3rd | **1 hour** |
| 4th and later | **24 hours** (cap) |
| Escalation window | `users.lockout_count` increments if `last_lockout_at` is within the trailing 24 h; otherwise it resets to 1 |
| Reset | Successful sign-in sets `access_failed_count = 0` and `lockout_count = 0` |
| Password reset | A successful reset **clears the lockout** (`lockout_end = NULL`, both counters 0) |
| Notification | Each `lockout_started` emails the account owner: time (user's time zone), IP, approximate user agent, and a "Wasn't you? Reset your password" link |
| Client response while locked | Identical to a wrong password (`401 invalid_credentials`). The SPA shows the generic hint "Too many failed attempts can temporarily lock an account. Check your email or reset your password." after 3 consecutive failures in the same browser |
| Demo user | Not subject to lockout (password login disabled) |

The backend sets the lockout with `UserManager.SetLockoutEndDateAsync` using the progressive duration. Identity's default fixed `DefaultLockoutTimeSpan` is **not** used.

### 2.5 Registration, Email Confirmation, Password Reset

| Route | Behavior |
|:------|:---------|
| `POST /api/auth/register` `{ email, password, displayName, timeZone }` | Always returns `202 Accepted` with the same body, whether or not the email exists (no enumeration). Sends a confirmation email, or an "account already exists" email to the existing owner |
| `POST /api/auth/confirm-email` `{ userId, token }` | 204 or `400 code=invalid_token` |
| `POST /api/auth/forgot-password` `{ email }` | Always `202` |
| `POST /api/auth/reset-password` `{ email, token, newPassword }` | 204 (clears lockout, revokes sessions) or `400 code=invalid_token` |

**Password policy (NIST SP 800-63B):**
- Length 12–128 characters; no composition rules.
- Rejected if found in Have I Been Pwned's Pwned Passwords range API (k-anonymity; only a 5-character hash prefix is sent). The check **fails open** if the API is unreachable.
- Hashing: Identity PBKDF2-HMAC-SHA512, 100,000+ iterations (the Identity v3 default or higher).

### 2.6 Audit Requirements

Every auth route writes `audit_events` (BLU-002 §3.17):
- **Every** login attempt (`login_attempt` with outcome, reason, attempted email, IP, user agent)
- Every MFA challenge
- `lockout_started` and `lockout_cleared`
- Password reset and change
- `logout`

**Client IP** comes from `ForwardedHeadersMiddleware`, trusting **only** the Container Apps ingress network. Spoofed `X-Forwarded-For` headers from clients are ignored (Tester verifies).

---

## 3. Error Response Format

All errors use **RFC 9457 Problem Details** (`application/problem+json`) with two extensions: `code` (stable, snake_case, machine-readable) and `traceId`.

```json
{
  "type": "https://headroom.app/errors/not_found",
  "title": "Resource not found",
  "status": 404,
  "detail": "Account was not found.",
  "instance": "/api/accounts/0193f1b2-...",
  "code": "not_found",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

### 3.1 Validation Errors (422)

```json
{
  "type": "https://headroom.app/errors/validation",
  "title": "Validation failed",
  "status": 422,
  "code": "validation_failed",
  "detail": "One or more fields failed validation.",
  "errors": {
    "targetAmount": ["Must be greater than 0."],
    "targetDate": ["Must be in the future."]
  },
  "traceId": "..."
}
```

`errors` keys are **camelCase JSON property paths** (e.g., `budgets[2].plannedAmount`), so the frontend can map them to form fields.

### 3.2 Status Codes and Error Codes

| Scenario | HTTP | `code` | Frontend handles |
|:---------|:-----|:-------|:-----------------|
| GET success | 200 | — | Render |
| Create success | 201 + `Location` | — | Navigate / invalidate cache |
| Update success | 200 | — | Update cache |
| Delete / command with no body | 204 | — | Remove from cache |
| Accepted async work (sync started, registration) | 202 | — | Show pending state |
| Malformed JSON / bad token in link | 400 | `bad_request`, `invalid_token` | Generic error |
| Not signed in / session expired | 401 | `unauthenticated` | Redirect to `/login?returnTo=` |
| Bad credentials (incl. lockout) | 401 | `invalid_credentials` | Login form error |
| Signed in but not allowed (non-admin, demo write to protected op, real linking not enabled, MFA not enrolled) | 403 | `forbidden`, `mfa_required_for_action`, `real_linking_disabled`, `email_unconfirmed` | Explain or route to MFA setup |
| Not found **or not owned** (never 403, which would reveal existence) | 404 | `not_found` | Not-found state |
| Duplicate (e.g., institution already linked) | 409 | `conflict`, `duplicate_connection` | Message |
| Validation | 422 | `validation_failed` | Inline field errors |
| Provider needs the user to re-authenticate | 409 | `connection_reauth_required` | Show "Reconnect" (Plaid Link update mode) |
| Provider unavailable | 502 | `provider_unavailable` | Retry later toast |
| Rate limited | 429 + `Retry-After` | `rate_limited` | Disable and retry after |
| Unhandled | 500 | `internal_error` | Generic error; show `traceId` |

Production responses never include stack traces, SQL, provider raw errors, or tokens.

---

## 4. CORS Policy

| Environment | Policy |
|:------------|:-------|
| Production | **None registered.** Same origin. |
| Local | None needed (Vite proxy). A `Development`-only policy allowing `http://localhost:5173` with credentials exists solely for tools such as Scalar/Swagger UI |

```csharp
// Program.cs (Development only)
if (builder.Environment.IsDevelopment())
    builder.Services.AddCors(o => o.AddPolicy("dev", p => p
        .WithOrigins("http://localhost:5173").AllowCredentials()
        .WithHeaders("Content-Type", "X-XSRF-TOKEN").WithMethods("GET","POST","PUT","PATCH","DELETE")));
```

```ts
// frontend api client (openapi-fetch)
const client = createClient<paths>({ baseUrl: "/", credentials: "same-origin" });
client.use({ onRequest: ({ request }) => {
  if (request.method !== "GET") request.headers.set("X-XSRF-TOKEN", readCookie("XSRF-TOKEN") ?? "");
  return request;
}});
```

---

## 5. Security Headers (all responses)

| Header | Value |
|:-------|:------|
| `Strict-Transport-Security` | `max-age=31536000; includeSubDomains` (production) |
| `Content-Security-Policy` | `default-src 'self'; script-src 'self' https://cdn.plaid.com; frame-src https://cdn.plaid.com; connect-src 'self' https://production.plaid.com https://sandbox.plaid.com; img-src 'self' data:; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'` |
| `X-Content-Type-Options` | `nosniff` |
| `Referrer-Policy` | `strict-origin-when-cross-origin` |
| `Permissions-Policy` | `camera=(), microphone=(), geolocation=()` |
| `Cache-Control` (all `/api/*`) | `no-store` (financial data must not be cached by browsers or proxies) |

The Plaid domains in the CSP must be confirmed against Plaid Link's current documentation in SPR-00x (BCK item).

---

## 6. Rate Limiting (ASP.NET Core `RateLimiter`)

| Policy | Applies to | Partition | Limit |
|:-------|:-----------|:----------|:------|
| `auth` | `/api/auth/login`, `/login/mfa`, `/register`, `/forgot-password`, `/reset-password`, `/confirm-email`, `/resend-confirmation` | Client IP | **10 requests / minute**, fixed window |
| `demo` | `/api/auth/demo` | Client IP | 10 / minute |
| `sync` | `POST /api/connections/{id}/sync` | User | 6 / hour |
| `standard` | All other authenticated routes | User | 120 / minute, sliding window |
| Webhooks | `/api/webhooks/*` | None (signature-verified; idempotent) | — |

Responses: `429`, `Retry-After` in seconds, Problem `code=rate_limited`. Login attempts rejected by the limiter are still audited (`failure_reason = 'rate_limited'`).

---

## 7. Content Types

| Direction | Content-Type |
|:----------|:-------------|
| Request body | `application/json` (UTF-8) |
| Success response | `application/json` |
| Error response | `application/problem+json` |
| File upload (V2 CSV/OFX) | `multipart/form-data`, max 5 MB |
| Data export | `text/csv` (attachment) |

---

## 8. Request/Response Conventions

| Topic | Rule |
|:------|:-----|
| JSON casing | `camelCase` properties; enums as **camelCase strings** (`"surplusAndDeficit"`) |
| IDs | UUID v7 strings |
| Instants | ISO 8601 UTC, `"2026-12-09T15:04:05Z"` |
| Calendar dates | `"2026-12-09"` |
| Months | `"2026-12"` (path and query parameters) |
| Money | JSON **number** with at most 2 decimals, sign per BLU-002 (inflow +). **The frontend never computes financial totals**; every total, STS, progress %, and rollover comes from the API. Display formatting only |
| Percent | Number 0–100, 1 decimal max |
| Nulls | Nullable fields are **always present** with `null` (never omitted), so generated TS types stay exact |
| Pagination (transactions, audit) | Keyset cursor: `?limit=50&cursor=<opaque>`; response `{ "items": [...], "nextCursor": "..." \| null }`. `limit` 1–200, default 50 |
| Filtering | Query parameters, e.g., `?accountId=&categoryId=&from=2026-01-01&to=2026-01-31&search=` |
| Idempotency | `POST /api/connections/*/exchange` accepts an `Idempotency-Key` header (UUID). Replays within 24 h return the original result |
| Versioning | Unversioned `/api/*` for MVP; breaking changes go through `EVO-` and CON-002 amendment |

---

## 9. Compliance Checklist

- [x] Service endpoints defined for local and production
- [x] Auth strategy with frontend and backend responsibilities
- [x] Lockout, rate limiting, audit
- [x] Error shape, codes, and examples
- [x] Status codes consistent with BLU-003 §5
- [x] CORS (none in prod) with implementation snippets
- [x] Content types and conventions
- [ ] Plaid CSP domains verified against current Plaid docs (Developer, SPR-00x)
- [x] GOV-008 amendment A-1 (same-origin hosting) approved by Human (2026-12-09)
