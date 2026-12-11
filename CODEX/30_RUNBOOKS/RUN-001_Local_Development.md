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
