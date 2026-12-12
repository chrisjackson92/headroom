<#
.SYNOPSIS
  One-time, idempotent setup of GitHub Actions -> Azure OIDC for the Headroom deploy workflow (A-022).

.DESCRIPTION
  Creates (or reuses) an Entra app registration and service principal, a federated credential trusting
  repo:<Repo>:environment:<Environment>, and role assignments on the resource group:
    - Contributor
    - User Access Administrator (main.bicep creates role assignments)
  and, if the Key Vault already exists, Key Vault Secrets User (the workflow reads connection-string-headroom
  through the data plane; Contributor does not grant that because the vault uses RBAC).

  No client secret is created: the credential is federated. Only non-secret IDs are printed. Safe to re-run.
  Run it yourself, signed in with `az login` as an Owner of the subscription / resource group. Nothing here runs
  automatically.

.PARAMETER SetGitHubVariables
  Also run `gh variable set` for AZURE_CLIENT_ID / AZURE_TENANT_ID / AZURE_SUBSCRIPTION_ID (needs `gh auth login`).

.EXAMPLE
  ./infra/azure/scripts/bootstrap-oidc.ps1 -SetGitHubVariables
#>
[CmdletBinding(SupportsShouldProcess)]
param(
  [string]$Repo = 'chrisjackson92/headroom',
  [string]$Environment = 'production',
  [string]$ResourceGroup = 'rg-headroom-prod',
  [string]$AppDisplayName = 'headroom-github-deploy',
  [switch]$SetGitHubVariables
)

$ErrorActionPreference = 'Stop'

function Invoke-Az {
  # Runs az and returns parsed JSON (or $null for empty output). Fails loudly on a non-zero exit code.
  $out = & az @args --only-show-errors 2>&1
  if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed: $out" }
  $text = ($out | Out-String).Trim()
  if ([string]::IsNullOrWhiteSpace($text)) { return $null }
  try { return $text | ConvertFrom-Json } catch { return $text }
}

$account = Invoke-Az account show
$subscriptionId = $account.id
$tenantId = $account.tenantId
$rgScope = "/subscriptions/$subscriptionId/resourceGroups/$ResourceGroup"
Write-Host "Subscription $subscriptionId, tenant $tenantId, scope $rgScope"

# Fail early (and read-only) if the resource group does not exist.
$null = Invoke-Az group show --name $ResourceGroup

# 1. App registration (reuse by display name).
$apps = @(Invoke-Az ad app list --display-name $AppDisplayName --query "[?displayName=='$AppDisplayName']" | Where-Object { $_ })
if ($apps.Count -gt 1) { throw "More than one app registration named '$AppDisplayName'; delete the extras first." }
if ($apps.Count -eq 1) {
  $app = $apps[0]
  Write-Host "App registration exists: $($app.appId)"
} else {
  if ($PSCmdlet.ShouldProcess($AppDisplayName, 'Create app registration')) {
    $app = Invoke-Az ad app create --display-name $AppDisplayName --sign-in-audience AzureADMyOrg
    Write-Host "Created app registration: $($app.appId)"
  } else { return }
}

# 2. Service principal.
$sp = @(Invoke-Az ad sp list --filter "appId eq '$($app.appId)'" | Where-Object { $_ })
if ($sp.Count -eq 0) {
  $sp = Invoke-Az ad sp create --id $app.appId
  Write-Host "Created service principal: $($sp.id)"
} else {
  $sp = $sp[0]
  Write-Host "Service principal exists: $($sp.id)"
}

# 3. Federated credential for the GitHub environment.
$subject = "repo:${Repo}:environment:${Environment}"
$credName = "github-$Environment"
$existing = @(Invoke-Az ad app federated-credential list --id $app.id | Where-Object { $_ })
if (@($existing | Where-Object { $_.subject -eq $subject }).Count -gt 0) {
  Write-Host "Federated credential for $subject exists"
} else {
  $body = @{
    name      = $credName
    issuer    = 'https://token.actions.githubusercontent.com'
    subject   = $subject
    audiences = @('api://AzureADTokenExchange')
  } | ConvertTo-Json -Compress
  $tmp = New-TemporaryFile
  try {
    Set-Content -Path $tmp -Value $body -Encoding utf8
    $null = Invoke-Az ad app federated-credential create --id $app.id --parameters "@$tmp"
  } finally { Remove-Item $tmp -Force -ErrorAction SilentlyContinue }
  Write-Host "Created federated credential for $subject"
}

# 4. Role assignments (idempotent: skip when already present).
function Grant-Role([string]$Role, [string]$Scope) {
  $has = @(Invoke-Az role assignment list --assignee $sp.id --role $Role --scope $Scope --query '[].id' | Where-Object { $_ })
  if ($has.Count -gt 0) { Write-Host "Role '$Role' already assigned on $Scope"; return }
  $null = Invoke-Az role assignment create --assignee-object-id $sp.id --assignee-principal-type ServicePrincipal `
    --role $Role --scope $Scope
  Write-Host "Assigned '$Role' on $Scope"
}

Grant-Role 'Contributor' $rgScope
Grant-Role 'User Access Administrator' $rgScope

$vaults = @(Invoke-Az keyvault list --resource-group $ResourceGroup --query '[].id' | Where-Object { $_ })
if ($vaults.Count -eq 1) {
  Grant-Role 'Key Vault Secrets User' $vaults[0]
} else {
  Write-Warning 'No Key Vault in the resource group yet (main.bicep not deployed). Re-run this script after the first infra deployment to grant Key Vault Secrets User.'
}

# 5. Output the (non-secret) identifiers the workflow reads from repository variables.
Write-Host ''
Write-Host "AZURE_CLIENT_ID       = $($app.appId)"
Write-Host "AZURE_TENANT_ID       = $tenantId"
Write-Host "AZURE_SUBSCRIPTION_ID = $subscriptionId"

if ($SetGitHubVariables) {
  gh variable set AZURE_CLIENT_ID --repo $Repo --body $app.appId
  gh variable set AZURE_TENANT_ID --repo $Repo --body $tenantId
  gh variable set AZURE_SUBSCRIPTION_ID --repo $Repo --body $subscriptionId
  Write-Host "Set repository variables on $Repo. Create the '$Environment' environment (Settings > Environments) with required reviewers if you want an approval gate."
} else {
  Write-Host "Set them with: gh variable set <NAME> --repo $Repo --body <value>"
}
