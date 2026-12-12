// Headroom application tier (SPR-002-ARCH A-022): the API Container App and the cron Jobs.
// Deployed by .github/workflows/deploy.yml on every release. The foundation (main.bicep) is deployed separately and
// rarely; this template only REFERENCES its identity, Key Vault and Container Apps environment, using the same
// deterministic names (see main.bicep). It creates no secrets.
targetScope = 'resourceGroup'

param location string = resourceGroup().location
param appName string = 'headroom'
param envName string = 'prod'

@description('Image reference, pinned by digest: ghcr.io/<owner>/headroom@sha256:...')
param image string

@description('CIDR ranges of the Container Apps ingress whose X-Forwarded-For is trusted (BLU-003 §10). REQUIRED in Production by the API. Confirm against the real ingress in A-023; the BLU-003 example 100.100.0.0/16 is a placeholder until then.')
param trustedProxyNetworks array = [ '100.100.0.0/16' ]

@description('Name of the Key Vault secret holding the ACS connection string (one-time manual step, see README).')
param acsSecretName string = 'acs-connection-string'

@description('Local part of the sender address on the Azure-managed ACS domain (the managed domain provisions DoNotReply).')
param emailSenderLocalPart string = 'DoNotReply'

@description('Create the cron Jobs. Names not yet registered in the image exit 2 until SPR-003 ships them.')
param deployJobs bool = true

var tags = {
  app: appName
  env: envName
}
var suffix = uniqueString(resourceGroup().id)
var kvName = 'kv-hr-${take(suffix, 10)}'
var emailServiceName = 'email-${appName}-${envName}-${take(suffix, 6)}'
var appResourceName = 'ca-${appName}-${envName}'

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: 'id-${appName}-${envName}'
}

resource vault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: kvName
}

resource containerEnv 'Microsoft.App/managedEnvironments@2024-03-01' existing = {
  name: 'cae-${appName}-${envName}'
}

resource emailService 'Microsoft.Communication/emailServices@2023-04-01' existing = {
  name: emailServiceName
}

resource emailDomain 'Microsoft.Communication/emailServices/domains@2023-04-01' existing = {
  parent: emailService
  name: 'AzureManagedDomain'
}

// The app FQDN is deterministic: <app>.<environment default domain>. Computing it avoids a self-reference.
var publicHost = '${appResourceName}.${containerEnv.properties.defaultDomain}'
var publicBaseUrl = 'https://${publicHost}'

var secrets = [
  {
    name: 'connection-string'
    keyVaultUrl: '${vault.properties.vaultUri}secrets/connection-string-headroom'
  }
  {
    name: 'acs-connection-string'
    keyVaultUrl: '${vault.properties.vaultUri}secrets/${acsSecretName}'
  }
]

var secretEnv = [
  {
    name: 'ConnectionStrings__Headroom'
    secretRef: 'connection-string'
  }
  {
    name: 'Email__AcsConnectionString'
    secretRef: 'acs-connection-string'
  }
]

// BLU-003 §10. Array settings bind as Name__0, Name__1, ...
var trustedProxyEnv = [for (cidr, i) in trustedProxyNetworks: {
  name: 'Security__TrustedProxyNetworks__${i}'
  value: cidr
}]

var env = concat(
  [
    {
      name: 'ASPNETCORE_ENVIRONMENT'
      value: 'Production'
    }
    {
      name: 'App__PublicBaseUrl'
      value: publicBaseUrl
    }
    {
      name: 'Plaid__WebhookUrl'
      value: '${publicBaseUrl}/api/webhooks/plaid'
    }
    {
      name: 'Crypto__KeyVaultKeyId'
      value: '${vault.properties.vaultUri}keys/hr-kek'
    }
    {
      name: 'Email__Provider'
      value: 'acs'
    }
    {
      name: 'Email__From'
      value: '${emailSenderLocalPart}@${emailDomain.properties.mailFromSenderDomain}'
    }
  ],
  trustedProxyEnv
)

// GOV-008 §8 (UTC).
var jobDefinitions = [
  { name: 'sync-connections', cron: '0 */6 * * *' }
  { name: 'snapshot-balances', cron: '0 8 * * *' }
  { name: 'close-months', cron: '0 9 * * *' }
  { name: 'detect-recurring', cron: '0 10 * * *' }
  { name: 'reset-demo', cron: '0 11 * * *' }
]

module api 'modules/containerApp.bicep' = {
  name: 'containerApp'
  params: {
    name: appResourceName
    location: location
    tags: tags
    environmentId: containerEnv.id
    identityId: identity.id
    identityClientId: identity.properties.clientId
    image: image
    env: env
    secrets: secrets
    secretEnv: secretEnv
  }
}

module jobs 'modules/jobs.bicep' = if (deployJobs) {
  name: 'jobs'
  params: {
    location: location
    tags: tags
    environmentId: containerEnv.id
    identityId: identity.id
    identityClientId: identity.properties.clientId
    image: image
    env: env
    secrets: secrets
    secretEnv: secretEnv
    jobs: jobDefinitions
  }
}

output appName string = api.outputs.name
output appFqdn string = api.outputs.fqdn
output publicBaseUrl string = publicBaseUrl
