---
id: GOV-008
title: "Infrastructure & Operations Standard — Headroom"
type: reference
status: APPROVED
owner: architect
agents: [all]
tags: [governance, standards, infrastructure, deployment, operations]
related: [GOV-007, BLU-003, BLU-004, PRJ-001, RES-001]
created: 2026-03-24
updated: 2026-12-09
version: 1.2.0
---

> **BLUF:** A monorepo deployed to **Azure** (one Container Apps image serving the SPA + API, Container Apps Jobs, PostgreSQL Flexible Server, ACS Email), built with GitHub Actions and Bicep. Estimated cost: **about $0–3/month during the Azure free-account year and about $16–19/month after**, within the $20 cap. The app is built **cloud-portable**: one Docker image, standard PostgreSQL, and platform-neutral job entrypoints. A fully specified **AWS** alternative (§12) and a **low-cost PaaS** fallback (§13) are kept ready. **APPROVED by the Human on 2026-12-09.** Slightly exceeding $20/month (for example Azure PG + Plaid Pay As You Go ≈ $23) is acceptable per the Human.

# Infrastructure & Operations Standard

> **"Architecture assumes. Infrastructure decides."**

> [!NOTE]
> Prices come from third-party sources as of 2026-12-09 unless marked as verified. Confirm in the Azure / AWS pricing calculators before provisioning (BCK-002 task).

---

## 1. Guiding Constraints

| Constraint | Source |
|:-----------|:-------|
| ~$20/month steady-state; slightly over is acceptable | Human, 2026-12-09 |
| Backend C# / ASP.NET Core; frontend React + TypeScript | PRJ-001 §8 |
| Public demo must be reachable by a reviewer at any time | PRJ-001 §1 |
| Real financial data for the owner; treat as sensitive PII | PRJ-001 §6 |
| Portability: switching clouds must not require application code changes | Human request, 2026-12-09 |

---

## 2. Deployment Model

| Decision | Value |
|:---------|:------|
| **Deployment target** | API: Azure Container Apps (Consumption, scale-to-zero). Frontend: built SPA served by the same container, same origin (A-1). Jobs: Container Apps Jobs (cron) |
| **Cloud provider** | **Azure (approved 2026-12-09)**. AWS alternative in §12 |
| **Environment count** | `local` (Docker Compose) and `prod`. The public demo runs in `prod` as a seeded demo user. A `staging` slot is deferred until it is needed |
| **Production hostname** | `headroom-finance.<tld>` or the Azure default hostnames until a domain is bought (~$10–15/yr, outside the monthly budget) |

### Why Azure

1. **Resume alignment:** C#/.NET roles routinely list Azure. "ASP.NET Core on Azure Container Apps, Bicep IaC, GitHub Actions CI/CD" is a strong line.
2. **Free grants match the traffic:** Container Apps gives 180,000 vCPU-s, 360,000 GiB-s, and 2M requests free per month. Container Apps includes managed TLS and custom domains.
3. **First-class .NET tooling:** Aspire, the `azd` CLI, and App Insights / OpenTelemetry.

---

## 3. Repository Structure

| Decision | Value |
|:---------|:------|
| **Structure** | **Monorepo** with CODEX at the root |
| **Repo** | `github.com/<owner>/headroom` (fall back to `headroom-finance` if the name is taken). Public |

```
headroom/
├── CODEX/                      # Governance and design docs (this system)
├── backend/
│   ├── src/Headroom.Api/       # ASP.NET Core 10 Web API + serves SPA (wwwroot)
│   ├── src/Headroom.Application/  # Services, DTOs, ports (A-3)
│   ├── src/Headroom.Domain/    # Entities, budgeting engine (BLU-005), pure logic
│   ├── src/Headroom.Infrastructure/  # EF Core, providers (Plaid/SimpleFIN/Schwab), crypto
│   ├── src/Headroom.Jobs/      # Job entrypoints (sync, snapshots, month-close)
│   └── tests/                  # xUnit unit + integration (Testcontainers Postgres)
├── frontend/                   # React + Vite + TS
├── infra/
│   ├── azure/                  # Bicep (primary)
│   └── aws/                    # Terraform or CDK (alternative, §12; written only if adopted)
├── docker-compose.yml          # Local Postgres + API
└── .github/workflows/          # CI (build, test, lint) and CD (deploy on tag/main)
```

| Repository | Machine | Agent | Port (local) | Database |
|:-----------|:--------|:------|:-------------|:---------|
| `headroom/backend` | Local dev | Backend Developer | 5080 | `headroom` |
| `headroom/frontend` | Local dev | Frontend Developer | 5173 | — |

The CODEX lives inside the monorepo, so no submodule is needed.

---

## 4. Database Ownership

| Database | Owner Service | Schema Owner Agent | Notes |
|:---------|:-------------|:-------------------|:------|
| `headroom` (PostgreSQL 16+) | Headroom.Api / Headroom.Jobs | Backend | EF Core migrations are the only schema mechanism and must match BLU-002 |

- **Cross-service data access:** N/A. A single backend owns all data; the frontend uses the API only.
- **Hosting:** Azure Database for PostgreSQL Flexible Server, Burstable **B1ms**, 32 GiB storage.
  - About $12.4/month compute + about $3.7/month storage (third-party figures).
  - New Azure free accounts include 12 months of B1ms (750 hrs/month); verify at signup.
- **Cost-floor fallback:** **Neon** serverless Postgres free tier, ~$0. Limits are unverified, so check before adopting. Only the connection string changes.
- **Network:** public endpoint with firewall rules limited to Azure services and the owner's IP. TLS is required (`sslmode=require`). A VNet / private endpoint is deferred because it adds cost.

---

## 5. File Storage

| Decision | Value |
|:---------|:------|
| **Storage model** | N/A for MVP |
| **V2 (CSV/OFX import)** | Files are parsed in memory and not stored. If retention is ever needed: Azure Blob (Hot, LRS), pennies/month |
| **Max upload** | 5 MB |
| **Allowed types** | `.csv`, `.ofx`, `.qfx` |

---

## 6. Shared Types Strategy

**Selected:** **(b) Contract-first + generated client**

- **Source of truth:** the CON-002 doc. The backend exposes OpenAPI 3.1 through `Microsoft.AspNetCore.OpenApi`.
- **Frontend types:** generated by `openapi-typescript` (plus `openapi-fetch`) from the backend's `openapi.json`.
- **CI drift check:** CI fails if the committed `openapi.json` or the generated types are out of date. Developers never hand-write DTO types on the frontend.

---

## 7. Service Communication & External Integrations

| Decision | Value |
|:---------|:------|
| **Transport** | HTTPS / JSON (REST) |
| **User auth** | Defined in CON-001. Proposed: ASP.NET Core Identity with HttpOnly, Secure, SameSite cookies and CSRF protection |
| **Base URLs (local)** | Web `http://localhost:5173` (Vite proxies `/api` → API `http://localhost:5080`). Prod: one origin (CON-001 §1) |
| **Aggregators** | Provider chosen **per connection** (RES-001 §4): Plaid Sandbox (everyone), Plaid Trial (owner allowlist), SimpleFIN (V2), Schwab Trader API (owner, optional, see RES-001 §5) |
| **Inbound webhooks** | `POST /api/webhooks/plaid`. JWT verification of Plaid's `Plaid-Verification` header is required |

---

## 8. Background Jobs

Scale-to-zero means **no in-process schedulers** (no Hangfire or Quartz timers inside the API). Every job is a command in the same image:

```
dotnet Headroom.Jobs.dll <job-name>
```

The platform's scheduler triggers it.

| Job | Schedule (UTC) | Purpose |
|:----|:---------------|:--------|
| `sync-connections` | every 6 h | Incremental transaction/balance sync for all active connections. Respects provider quotas (SimpleFIN ≤ 24/day; Schwab token refresh) |
| `snapshot-balances` | daily 08:00 | Net worth history (PRJ-001 §5.4) |
| `close-months` | daily 09:00 | Finalize rollover for any month that ended in the user's time zone (BLU-005 §3) |
| `detect-recurring` | daily 10:00 | Recurring/income detection |
| `reset-demo` | daily 11:00 | Re-seed the demo user to a known state |

- **Azure:** Container Apps Jobs (cron trigger). These consume the same free grant.
- **Idempotency:** every job must be safe to re-run (GOV-004).
- **Concurrency:** a Postgres advisory lock prevents overlapping runs.

---

## 9. Secrets & Encryption

| Item | Mechanism |
|:-----|:----------|
| App secrets (DB connection, Plaid client/secret per env, Schwab app key) | Azure Key Vault (Standard), referenced as Container Apps secrets. Cost ≈ $0 at this volume |
| Provider access tokens at rest (Plaid `access_token`, SimpleFIN Access URL, Schwab refresh token) | Envelope encryption: AES-256-GCM per record with a data key; the data key is wrapped by a Key Vault key. Never logged; never returned by the API |
| Local dev | `dotnet user-secrets`; `.env` is git-ignored. No real credentials are ever committed (GOV-009) |

---

## 10. Production Environment (Azure)

| Component | Spec | Est. $/mo |
|:----------|:-----|----------:|
| Container Apps environment (Consumption) | API: 0.5 vCPU / 1 GiB, min replicas 0, max 2. Jobs as above | ~0 (within free grant) |
| SPA hosting | Static files from the API container (A-1) | 0 |
| Azure Communication Services Email | Pay per email (A-2) | ~0 |
| PostgreSQL Flexible Server | B1ms, 32 GiB, 7-day backups | 0 (free-account year), then ~16 |
| Container registry | **GitHub Container Registry** (ghcr.io), free; Azure Container Registry Basic (~$5) is avoided | 0 |
| Key Vault | Standard | < 0.10 |
| Log Analytics / App Insights | Daily ingestion cap 0.15 GB; sampling on | 0–2 |
| **Subtotal (hosting)** | | **~$0–3 (year 1) → ~$16–19** |
| Plaid (if upgraded past Trial to Pay As You Go) | ~9 accounts (RES-001 §7.4) | 0 on Trial; ~3–4 |
| **Total incl. data** | | **~$0–3 (year 1) → ~$16–23** |

> [!WARNING]
> After year 1, Azure PG plus Plaid Pay As You Go can exceed $20. Mitigation, in order: (1) stay on the Plaid Trial (free); (2) move the DB to Neon free (−$16); (3) drop Liabilities (−$0.80).

- **Cold start:** with min replicas = 0, the first request after idle takes about 2–5 s. Acceptable for a portfolio project. Set min replicas = 1 temporarily during interviews or demos.
- **Budget guardrail:** an Azure Cost Management budget alert at $15 and $20.

### TLS / Firewall

- **TLS:** managed by Azure Container Apps. HTTPS only; HSTS on.
- **CORS:** none in production; same origin (CON-001 §4).

---

## 11. Backup, Recovery & Observability

| Decision | Value |
|:---------|:------|
| **Backups** | Azure PG automated backups, 7-day point-in-time restore (included). Plus a weekly `pg_dump` exported by a job to the owner's storage |
| **Restore procedure** | RUN-00x (to be written in BCK-002) |
| **Error tracking / logs** | OpenTelemetry → Application Insights. Structured JSON logs per GOV-006. PII and tokens are redacted |
| **Health checks** | `GET /health/live` and `GET /health/ready` (includes a DB check) |
| **Uptime monitoring** | None in MVP (pings would defeat scale-to-zero). A daily synthetic check runs in GitHub Actions |

---

## 12. Alternative Plan — AWS

The same image, database engine, and job commands are used; only infra and wiring change.

| Component | AWS service | Est. $/mo | Notes |
|:----------|:------------|----------:|:------|
| API | **Lambda** (ASP.NET Core via `Amazon.Lambda.AspNetCoreServer.Hosting`) + API Gateway HTTP API | ~0–1 | Scale-to-zero. Consider SnapStart for .NET to cut cold starts. Alternative: ECS Fargate (0.25 vCPU) at about $9+ with no scale-to-zero |
| Jobs | EventBridge Scheduler → Lambda (same handler, `job-name` in the payload) | ~0 | 15-min Lambda max; sync must be batched/resumable |
| Frontend | S3 + CloudFront | ~0–1 | |
| Database | RDS PostgreSQL db.t4g.micro, 20 GB gp3, or Neon free | ~15 (+$3.65 public IPv4), or 0 | The 12-month RDS free tier ended for accounts opened after 2025-07-15; new accounts get $100–200 in credits instead |
| Secrets | SSM Parameter Store (SecureString) + 1 KMS key | ~1 | Secrets Manager ($0.40/secret) is avoided |
| Logs | CloudWatch Logs, 7-day retention | ~0–1 | |
| **Total** | | **~$17–20 with RDS; ~$2–4 with Neon** | |

> [!WARNING]
> **AWS cost trap:** if Lambda is placed inside a VPC to reach a private RDS, outbound calls to Plaid need a **NAT Gateway (~$32+/month)**, which breaks the budget. The plan keeps Lambda **outside** the VPC and RDS publicly reachable, restricted by security group and TLS, or uses Neon.

---

## 13. Fallback Plan — Low-cost PaaS

| Component | Service | Est. $/mo |
|:----------|:--------|----------:|
| API + jobs | Fly.io machine (shared-cpu, 512 MB–1 GB) with scheduled machines | ~3–7 |
| Frontend | Cloudflare Pages or Netlify (free) | 0 |
| Database | Neon free | 0 |
| **Total** | | **~$3–7** |

Use this if Azure billing surprises occur or the Human prefers minimum cost over resume alignment.

---

## 14. Decisions Requiring Human Approval

| # | Decision | Recommendation |
|:--|:---------|:---------------|
| I-1 | Primary cloud | **APPROVED 2026-12-09: Azure** |
| I-2 | Database | **APPROVED 2026-12-09**: Azure PG B1ms; Neon as the cost-floor fallback |
| I-3 | Monorepo, public on GitHub | **APPROVED 2026-12-09** |
| I-4 | Environments | **APPROVED 2026-12-09**: `local` + `prod` only for MVP |
| I-5 | Buy a domain (~$10–15/yr) | **APPROVED 2026-12-09**: defer until MVP deploys |

---

## 15. Amendments

All three were **APPROVED by the Human on 2026-12-09** and are applied in the sections above.

| # | Change | Reason | Cost impact |
|:--|:-------|:-------|:------------|
| A-1 | **Serve the SPA from the API container (same origin)**; drop Static Web Apps from §2 and §10 | SWA (`*.azurestaticapps.net`) and Container Apps (`*.azurecontainerapps.io`) are different sites. The session cookie would be cross-site and blocked by Safari/Chrome third-party cookie protections. SWA's linked-backend proxy needs the Standard plan ($9/mo). Same origin enables `SameSite=Strict` and removes CORS (CON-001 §1) | $0. Trade-off: no CDN, and the first page load shares the API's 2–5 s cold start |
| A-2 | Add **Azure Communication Services Email** (prod) and **Mailpit** (local Docker) | Confirmation, password reset, and lockout notification emails (CON-001 §2.4–2.5) | ~$0 (pay per email, fractions of a cent) + free Azure-managed sender domain until the custom domain is bought |
| A-3 | **.NET 10 LTS** instead of .NET 9; backend gains a `Headroom.Application` project (BLU-003 §3) | .NET 10 is the current LTS (Nov 2025). Clean Architecture needs an Application layer | $0 |
