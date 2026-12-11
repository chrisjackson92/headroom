// Headroom production infrastructure (SPR-002-ARCH A-021). Scope: existing resource group.
// The Container App and Jobs are added by A-022. See README.md.
targetScope = 'resourceGroup'

@description('Azure region; must match the resource group.')
param location string = resourceGroup().location

@description('Short app name used in resource names.')
param appName string = 'headroom'

@description('Environment name used in resource names and tags.')
param envName string = 'prod'

@description('True ONLY on the very first deployment: generates the PostgreSQL admin password and stores it (and the connection string) in Key Vault. Every later deployment leaves the server password and both secrets untouched.')
param firstDeploy bool = false

@description('Generated at deploy time (newGuid() is only legal as a parameter default). Used only when firstDeploy is true; never supply a value.')
@secure()
param pgAdminPasswordSeed string = newGuid()

// Empty means "do not touch the password or the Key Vault secrets" (see modules/postgres.bicep).
var pgAdminPassword = firstDeploy ? pgAdminPasswordSeed : ''

var tags = {
  app: appName
  env: envName
}
// Deterministic, globally-unique-safe suffix derived from the resource group.
var suffix = uniqueString(resourceGroup().id)

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    name: 'log-${appName}-${envName}'
    location: location
    tags: tags
  }
}

module identity 'modules/identity.bicep' = {
  name: 'identity'
  params: {
    name: 'id-${appName}-${envName}'
    location: location
    tags: tags
  }
}

module containerEnv 'modules/containerEnv.bicep' = {
  name: 'containerEnv'
  params: {
    name: 'cae-${appName}-${envName}'
    location: location
    tags: tags
    logAnalyticsName: monitoring.outputs.name
  }
}

module keyVault 'modules/keyvault.bicep' = {
  name: 'keyVault'
  params: {
    name: 'kv-hr-${take(suffix, 10)}' // 3-24 chars
    location: location
    tags: tags
    identityPrincipalId: identity.outputs.principalId
  }
}

module postgres 'modules/postgres.bicep' = {
  name: 'postgres'
  params: {
    name: 'psql-${appName}-${envName}-${take(suffix, 6)}'
    location: location
    tags: tags
    keyVaultName: keyVault.outputs.name
    adminPassword: pgAdminPassword
  }
}

module communication 'modules/communication.bicep' = {
  name: 'communication'
  params: {
    emailServiceName: 'email-${appName}-${envName}-${take(suffix, 6)}'
    communicationServiceName: 'acs-${appName}-${envName}-${take(suffix, 6)}'
    tags: tags
  }
}

output keyVaultName string = keyVault.outputs.name
output kekKeyId string = keyVault.outputs.kekKeyId
output postgresFqdn string = postgres.outputs.fqdn
output connectionSecretUri string = postgres.outputs.connectionSecretUri
output containerEnvName string = containerEnv.outputs.name
output containerEnvDefaultDomain string = containerEnv.outputs.defaultDomain
output identityId string = identity.outputs.id
output identityClientId string = identity.outputs.clientId
output emailSenderDomain string = communication.outputs.senderDomain
