using 'main.bicep'

// Production. No secrets here: pgAdminPassword defaults to newGuid() at deploy time.
param appName = 'headroom'
param envName = 'prod'
param location = 'eastus2'
