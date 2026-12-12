---
id: RUN-001
title: "Local Development — Headroom"
type: how-to
status: APPROVED
owner: architect
agents: [all]
tags: [workflow, setup, operations]
related: [GOV-008, GOV-009, CON-001, AGT-002-BE, AGT-002-FE]
created: 2026-12-11
updated: 2026-12-11
version: 1.0.0
---

> **BLUF:** To run Headroom locally, start Postgres and Mailpit with Docker Compose, run the API on `:5080`, and run the Vite dev server on `:5173`. Open `http://localhost:5173`. Backend setup commands are kept in `backend/README.md`, which is the single source for them.

# Local Development

## Prerequisites

| Tool | Version | Check |
|:-----|:--------|:------|
| .NET SDK | 10.0.4xx | `dotnet --list-sdks` |
| Node.js | 24 LTS | `node --version` |
| Docker Desktop | current (needs WSL2 on Windows: `wsl --install`) | `docker info` |

## Ports

| Service | Address |
|:--------|:--------|
| App (Vite, proxies `/api`) | `http://localhost:5173` |
| API | `http://localhost:5080` (Scalar at `/scalar`) |
| PostgreSQL | `localhost:5432` |
| Mailpit | UI `http://localhost:8025`, SMTP `:1025` |

## Start

**One command:** from the repo root run `npm start`. It creates `.env` and the local user-secrets on first run, starts Postgres and Mailpit, applies migrations, then runs the API (`:5080`) and the Vite app (`:5173`). Ctrl+C stops the API and the app; `npm stop` stops the containers. The manual steps below do the same thing one at a time.

1. **Backend:** follow *Quick start* in `backend/README.md` (`.env`, `docker compose up -d`, user-secrets, `dotnet ef database update`, `dotnet run`).
2. **Frontend:**
   ```bash
   cd frontend
   npm ci
   npm run dev
   ```

## After the API contract changes

```bash
dotnet build backend/Headroom.sln          # rewrites backend/openapi.json
cd frontend && npm run gen:api             # rewrites src/lib/api/schema.d.ts
```

Commit both files. CI fails if either is stale.

## After BLU-004 §7 or BLU-006 changes

```bash
cd frontend && npm run design:sync         # regenerates PRODUCT.md and DESIGN.md
```

## Auth E2E (real backend)

`frontend/e2e/auth.spec.ts` (SPR-002-ARCH A-027) runs register → confirm (Mailpit) → sign in → MFA → lockout → reset → recovery code against the real API, PostgreSQL and Mailpit. It uses its own throwaway stack (`docker-compose.e2e.yml`, tmpfs database) so it never touches the development database. The default `npm run test:e2e` ignores it.

```bash
export E2E_PG_PASSWORD="$(openssl rand -hex 16)"      # throwaway; add E2E_PG_PORT / E2E_SMTP_PORT / E2E_MAILPIT_PORT / E2E_API_PORT / E2E_WEB_PORT if the defaults are taken
docker compose -f docker-compose.e2e.yml up -d --wait
dotnet ef database update --project backend/src/Headroom.Infrastructure --startup-project backend/src/Headroom.Infrastructure \
  --connection "Host=127.0.0.1;Port=5432;Database=headroom;Username=headroom;Password=$E2E_PG_PASSWORD"
cd frontend && npm run test:e2e:auth                  # starts the API and `vite preview` itself
docker compose -f docker-compose.e2e.yml down -v
```

CI runs the same steps in `.github/workflows/e2e-auth.yml` for changes under `backend/` or `frontend/`.

## Connections E2E (real backend and real Plaid Sandbox)

`frontend/e2e/connections.spec.ts` (SPR-003-ARCH A-033) runs register, confirm (Mailpit), sign in, link Plaid Sandbox (First Platypus Bank, `user_good` / `pass_good`), sync, accounts and net worth, disconnect with keep history (history stays, credential column emptied), delete account, and a failed sign-in afterwards. It uses the same throwaway stack as the auth suite plus the real Plaid Sandbox keys. The default `npm run test:e2e` and CI ignore it.

Keys come from `E2E_PLAID_CLIENT_ID` / `E2E_PLAID_SECRET`, or else from your `dotnet user-secrets` (`Plaid:Sandbox:ClientId`, `Plaid:Sandbox:Secret` on `backend/src/Headroom.Api`), read by `frontend/e2e/support/plaid-keys.ts` and passed only to the API process environment. Without keys the spec skips itself and nothing is started. Trace, video and screenshots are off for this suite; never turn them on, and never print the keys.

```bash
export E2E_PG_PASSWORD="$(openssl rand -hex 16)"
docker compose -f docker-compose.e2e.yml up -d --wait
dotnet ef database update --project backend/src/Headroom.Infrastructure --startup-project backend/src/Headroom.Infrastructure \
  --connection "Host=127.0.0.1;Port=5432;Database=headroom;Username=headroom;Password=$E2E_PG_PASSWORD"
cd frontend && npm run test:e2e:connections
docker compose -f docker-compose.e2e.yml down -v
```

Notes: Plaid cannot send webhooks to localhost, so the spec relies on the sync the app runs when the link is made. The credential check runs `psql` in the compose container (`E2E_PG_CONTAINER`, default `headroom-e2e-postgres-1`) and is skipped with a note if docker is not on PATH. If Plaid changes Link's screens, fix `frontend/e2e/support/plaid-link.ts`.

## Troubleshooting

| Symptom | Cause and fix |
|:--------|:--------------|
| `Docker Desktop is unable to start` | WSL2 is missing: run `wsl --install` in an admin PowerShell |
| `docker: command not found` in an old terminal | Open a new terminal so PATH refreshes |
| API exits at startup naming a key | A required option is missing; set it with `dotnet user-secrets` |
| `relation "…" does not exist` | Migrations not applied: run `dotnet ef database update` |
| `/health/*` returns the app page in dev | Health routes are not proxied; call `http://localhost:5080/health/ready` directly |

## Secrets

Use `dotnet user-secrets` only. Never put secrets in `appsettings*.json`, in CODEX, or in chat. `.env` holds the local database password only and is git-ignored.
