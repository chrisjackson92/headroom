# Headroom Azure infrastructure (A-021)

Bicep for the production resource group `rg-headroom-prod` (eastus2). Governed by GOV-008 §9-§11.
The Container App and Jobs are NOT here; they are added by A-022 (deploy workflow).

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

`pgAdminPassword` is a `@secure()` parameter defaulting to `newGuid()`, so it is generated at deploy time and never
written to a file. The module stores it in Key Vault as `pg-admin-password` and builds `connection-string-headroom`
(BLU-003 `ConnectionStrings__Headroom`). Do not pass a value. Re-running a deployment generates a new password and
updates both the server and the secrets together; restart the app after redeploying.

## Validate (read-only)

```powershell
az bicep lint --file infra/azure/main.bicep
az deployment group what-if -g rg-headroom-prod --template-file infra/azure/main.bicep --parameters infra/azure/main.bicepparam
```

Deployment (`az deployment group create`) is run by the Human or by the A-022 workflow, not as part of A-021.

## Deployer prerequisites

The deploying principal needs Contributor plus User Access Administrator (or Owner) on the resource group, because
the template creates role assignments. Providers needed: Microsoft.App, OperationalInsights, KeyVault,
DBforPostgreSQL, Communication, ManagedIdentity (registered in A-020).

## Outputs for A-022

`keyVaultName`, `kekKeyId` (`Crypto__KeyVaultKeyId`), `postgresFqdn`, `connectionSecretUri`, `containerEnvName`,
`containerEnvDefaultDomain`, `identityId`, `identityClientId`, `emailSenderDomain` (`Email__From` domain).
`Email__AcsConnectionString` is not stored yet; it is added with the app in A-022.
