# Headroom

**Headroom** is a personal-finance web app. It connects bank, credit, loan, and brokerage accounts and gives you one clear number: **Safe-to-Spend**, what you can spend this month after bills and savings are set aside.

It also does the following:
- Categorizes transactions automatically
- Tracks net worth, recurring bills, and income
- Runs category budgets with rollover
- Tracks savings goals and spending limits
- Charts month-over-month and year-over-year trends

> **Status:** in development. Planning is complete; the MVP is being built in 8 phases. See [`CODEX/05_PROJECT/BCK-001_Developer_Backlog.md`](CODEX/05_PROJECT/BCK-001_Developer_Backlog.md).

## Stack

| Layer | Technology |
|:------|:-----------|
| Backend | .NET 10, ASP.NET Core, EF Core + PostgreSQL, Clean Architecture modular monolith |
| Frontend | Vite + React 19 + TypeScript (strict), TanStack Query, shadcn/ui + Tailwind v4, Recharts |
| Contract | OpenAPI generated from the backend → typed frontend client (`openapi-typescript` + `openapi-fetch`) |
| Aggregation | Plaid (Sandbox for everyone; real linking for allowlisted users) behind an `IAccountProvider` abstraction |
| Hosting | Azure Container Apps (scale to zero), Azure Database for PostgreSQL, Key Vault, GitHub Actions + Bicep |

## Repository Layout

```
CODEX/      Project governance, blueprints, contracts, sprints (start at CODEX/00_INDEX/README.md)
backend/    ASP.NET Core solution (from SPR-001-BE)
frontend/   React SPA (from SPR-001-FE)
infra/      Bicep templates for Azure (from SPR-002-ARCH)
```

## How This Project Is Built

Headroom is developed by a Human working with AI agents, governed by the **CODEX**: a Markdown operating system for the project.
- **Roles:** an Architect agent owns the design documents and audits every sprint. Backend and frontend developer agents implement sprint tasks against binding contracts (`CON-001`, `CON-002`).
- **Human gates:** the Human approves designs, merges, and releases.

## License

[MIT](LICENSE)
