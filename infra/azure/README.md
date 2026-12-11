# Headroom Azure infrastructure (A-021)

Bicep for the production resource group `rg-headroom-prod` (eastus2). Governed by GOV-008 ยง9-ยง11.
The foundation lives in `main.bicep`. The Container App and Jobs are `app.bicep` (A-022), deployed by `.github/workflows/deploy.yml`.

## Resources

| Module | Resource | Notes |
|:-------|:---------|:------|
| `monitoring` | Log Analytics `log-headroom-prod` | PerGB2018, 30-day retention, 0.15 GB/day cap |
| `identity` | Managed identity `id-headroom-prod` | Used by API and Jobs |
| `containerEnv` | Container Apps env `cae-headroom-prod` | Consumption only, logs to the workspace |
| `keyvault` | Key Vault `kv-hr-<hash>` | Standard, RBAC, soft-delete, purge protection, key `hr-kek`, identity gets Secrets User + Crypto User |
| `postgres` | PostgreSQL Flexible `psql-headroom-prod-<hash>` | B1ms, 32 GiB, PG 16, 7-day backups, TLS 1.2+ required, firewall = Azure services only, DB `headroom` |
| `communication` | ACS Email + Azure-managed domain + Communication Service | Pay per email |

All resources are tagged `app=headroom env=prod`. Names use `uniqueString(resourceGroup().id)` and are deterministic.

## Secrets

The PostgreSQL admin password is generated only when `firstDeploy=true` (a `@secure()` seed parameter defaulting to
`newGuid()`; never written to a file). The module stores it in Key Vault as `pg-admin-password` and builds
`connection-string-headroom` (BLU-003 `ConnectionStrings__Headroom`). With the default `firstDeploy=false` a re-run
does NOT touch the server password or either secret, so re-deploying never rotates the password. Rotating it is a
deliberate act: set `firstDeploy=true` again and restart the app and jobs afterwards.

## Validate (read-only)

```powershell
az bicep lint --file infra/azure/main.bicep
az deployment group what-if -g rg-headroom-prod --template-file infra/azure/main.bicep --parameters infra/azure/main.bicepparam
```

Deployment (`az deployment group create`) is run by the Human (foundation) or by the A-022 workflow (`app.bicep`).

## Deployer prerequisites

The deploying principal needs Contributor plus User Access Administrator (or Owner) on the resource group, because
the template creates role assignments. Providers needed: Microsoft.App, OperationalInsights, KeyVault,
DBforPostgreSQL, Communication, ManagedIdentity (registered in A-020).

## Outputs for A-022

`keyVaultName`, `kekKeyId` (`Crypto__KeyVaultKeyId`), `postgresFqdn`, `connectionSecretUri`, `containerEnvName`,
`containerEnvDefaultDomain`, `identityId`, `identityClientId`, `emailSenderDomain` (`Email__From` domain).
`Email__AcsConnectionString` is not stored by Bicep; see the one-time step below.

## Application tier and deploy workflow (A-022)

`app.bicep` (+ `modules/containerApp.bicep`, `modules/jobs.bicep`) creates the API Container App `ca-headroom-prod`
(0.5 vCPU / 1 GiB, min 0, max 2, external HTTPS ingress on 8080, `/health/live` and `/health/ready` probes) and one
cron Container Apps Job per GOV-008 ง8 (`job-headroom-<name>`, UTC schedules). It looks up the identity, Key Vault,
environment and ACS domain by their deterministic names (same formulas as `main.bicep`), pulls the two secrets as Key
Vault references through the managed identity, and sets the BLU-003 ง10 settings: `App__PublicBaseUrl`,
`Plaid__WebhookUrl`, `Crypto__KeyVaultKeyId`, `Email__Provider=acs`, `Email__From`, `Security__TrustedProxyNetworks__N`.

### One-time setup (Human)

1. First infra deployment, with `firstDeploy=true` (only ever once):
   `az deployment group create -g rg-headroom-prod -f infra/azure/main.bicep -p infra/azure/main.bicepparam -p firstDeploy=true`
2. Store the ACS connection string without printing it, as Key Vault secret `acs-connection-string`
   (Communication Service `acs-headroom-prod-<hash>` > Keys). Needs `Key Vault Secrets Officer` on the vault:
   `az keyvault secret set --vault-name <kv> --name acs-connection-string --value "<connection string>" -o none`
3. Run `infra/azure/scripts/bootstrap-oidc.ps1 -SetGitHubVariables` (idempotent; re-run after step 1 if the vault did not
   exist yet, to grant `Key Vault Secrets User`). Create the GitHub environment `production` (add required reviewers if wanted).
4. Optional repository variables: `AZURE_RESOURCE_GROUP` (default `rg-headroom-prod`), `TRUSTED_PROXY_NETWORKS`
   (comma-separated CIDRs). Until A-023 confirms the ingress range the default is the BLU-003 placeholder `100.100.0.0/16`;
   with a wrong value every client shares one IP for rate limiting and lockout metadata.
5. If the first image pull fails on a private package, make the `headroom` package public once (GitHub > Packages), or
   it inherits the repository visibility through the `org.opencontainers.image.source` label.

### Per release

Run the `deploy` workflow (Actions > deploy > Run workflow). It builds and pushes the image, builds the migration
bundle, logs in with OIDC, opens a single-IP firewall rule for the runner (removed in an `always()` step), applies the
migrations using the connection string read from Key Vault (masked), deploys `app.bicep` with the image pinned by
digest, and smoke-tests `/health/ready`. Until SPR-003 registers `sync-connections` etc., those jobs exit 2 on their
schedule; untick `deploy_jobs` to skip them.
