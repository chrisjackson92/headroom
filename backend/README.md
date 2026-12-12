# Headroom backend

ASP.NET Core 10 modular monolith (BLU-003). Layout: `src/` holds Domain → Application → Infrastructure → Api/Jobs,
and `tests/` holds the Domain, Application, Api and architecture test projects.

## Prerequisites

- .NET SDK 10.0.4xx
- Docker Desktop (local Postgres and Mailpit; Testcontainers in tests)

## Quick start

```bash
# 1. Local services (from the repo root)
cp .env.example .env                    # then set POSTGRES_PASSWORD to a local-only value
docker compose up -d                    # postgres:16 on 127.0.0.1:5432, Mailpit on :1025 (SMTP) / :8025 (UI)
docker compose ps                       # both services should report (healthy)

# 2. Secrets (one store, shared by Headroom.Api and Headroom.Jobs)
dotnet user-secrets set "ConnectionStrings:Headroom" \
  "Host=localhost;Port=5432;Database=headroom;Username=headroom;Password=<POSTGRES_PASSWORD>" \
  --project backend/src/Headroom.Api
dotnet user-secrets set "Crypto:LocalDevKek" "$(openssl rand -base64 32)" --project backend/src/Headroom.Api

# 3. Database
dotnet tool restore
dotnet ef database update --project backend/src/Headroom.Infrastructure --connection "<same connection string>"

# 4. Run the API on http://localhost:5080 (Scalar UI at /scalar in Development)
dotnet run --project backend/src/Headroom.Api --launch-profile http

# 5. Run a job
dotnet run --project backend/src/Headroom.Jobs -- noop

# 6. Quality gates (also run in CI)
dotnet build backend/Headroom.sln -warnaserror
dotnet test backend/Headroom.sln
dotnet format backend/Headroom.sln --verify-no-changes
```

`appsettings*.json` never contain secrets (GOV-008 §9). Startup fails fast and names the key when a required
option is missing (BLU-003 §10).

### Plaid Sandbox keys and connections (SPR-003)

The Human sets these; never paste them into code, logs or CODEX:

```bash
dotnet user-secrets set "Plaid:Sandbox:ClientId" "<client id>" --project backend/src/Headroom.Api
dotnet user-secrets set "Plaid:Sandbox:Secret"   "<secret>"    --project backend/src/Headroom.Api
```

Tests that call the real Sandbox skip themselves when the keys are absent; CI uses a scripted fake provider. Linking and syncing run in the API process (an in-memory queue and a background worker). Set `Plaid:WebhookUrl` to a public URL to receive Plaid webhooks. Scheduled work runs through the jobs CLI:

```bash
dotnet run --project backend/src/Headroom.Jobs -- sync-connections    # connections not synced for 6 h
dotnet run --project backend/src/Headroom.Jobs -- snapshot-balances   # one balance row per account and user-local date
```

## Email (SPR-002-BE)

Account mail (confirmation, password reset, lockout notice) is queued in process and sent by a background loop,
so a request never waits on the mail server. `Email:Provider` picks the sender:

| Provider | Use | Settings |
|:---------|:----|:---------|
| `smtp` | local development; sends to Mailpit | `Email:From`, `Email:SmtpHost` (default `localhost`), `Email:SmtpPort` (default `1025`) |
| `acs` | production; Azure Communication Services | `Email:From`, `Email:AcsConnectionString` (secret) |

After `docker compose up -d`, open http://localhost:8025 to read what the API sent. Links in the mail are built from
`App:PublicBaseUrl` and point at SPA routes (`/confirm-email`, `/reset-password`, `/forgot-password`). Queued mail
is lost if the process is killed; every flow that sends one can be repeated by the user.

Breached-password checks call `api.pwnedpasswords.com` (only the first 5 characters of the SHA-1 are sent). If it
cannot be reached within 5 seconds the password is accepted and a warning (event 3001) is logged.

## OpenAPI

Building `Headroom.Api` regenerates `backend/openapi.json` (build-time document generation). Commit it whenever a
route or DTO changes; CI fails if the committed file differs from the build output.

## Migrations

```bash
dotnet ef migrations add <Name> --project backend/src/Headroom.Infrastructure --output-dir Persistence/Migrations
dotnet ef migrations bundle --project backend/src/Headroom.Infrastructure --self-contained -o efbundle   # CD (A-022)
```

Every migration must match BLU-002 and keep a working `Down()`. Never edit a merged migration.

## Coverage

```bash
dotnet test backend/Headroom.sln --settings backend/coverage.runsettings --collect:"XPlat Code Coverage" --results-directory backend/TestResults
python backend/build/coverage_gate.py backend/TestResults
```

Gates: Headroom.Domain ≥ 95 % line and branch; overall ≥ 80 % line. Reports from all test projects are merged
line by line; auto-properties, migrations and generated code are excluded (`coverage.runsettings`).

## Docker

```bash
docker build -t headroom .                      # needs frontend/ (Node 24 stage → wwwroot)
docker build --target runtime -t headroom-api . # .NET stages only (no SPA)
docker run --rm headroom dotnet /app/jobs/Headroom.Jobs.dll noop   # jobs CLI from the same image
```
