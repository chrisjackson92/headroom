// PostgreSQL Flexible Server, Burstable B1ms, 32 GiB, PG 16, 7-day backups.
// Public access limited to the Azure-services rule (0.0.0.0 - 0.0.0.0); TLS required.
// The admin password is stored in Key Vault; it never appears in outputs or files.
param name string
param location string
param tags object
param keyVaultName string
param databaseName string = 'headroom'
param adminLogin string = 'hradmin'

@description('Admin password. Empty = leave the existing server password and Key Vault secrets untouched (every deployment after the first).')
@secure()
param adminPassword string

var setPassword = !empty(adminPassword)
var connectionSecretName = 'connection-string-headroom'

resource vault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

resource server 'Microsoft.DBforPostgreSQL/flexibleServers@2024-08-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: 'Standard_B1ms'
    tier: 'Burstable'
  }
  properties: {
    version: '16'
    administratorLogin: adminLogin
    administratorLoginPassword: setPassword ? adminPassword : null
    authConfig: {
      activeDirectoryAuth: 'Disabled'
      passwordAuth: 'Enabled'
    }
    storage: {
      storageSizeGB: 32
      autoGrow: 'Disabled'
    }
    backup: {
      backupRetentionDays: 7
      geoRedundantBackup: 'Disabled'
    }
    highAvailability: {
      mode: 'Disabled'
    }
    network: {
      publicNetworkAccess: 'Enabled'
    }
  }
}

resource requireTls 'Microsoft.DBforPostgreSQL/flexibleServers/configurations@2024-08-01' = {
  parent: server
  name: 'require_secure_transport'
  properties: {
    value: 'on'
    source: 'user-override'
  }
}

resource minTls 'Microsoft.DBforPostgreSQL/flexibleServers/configurations@2024-08-01' = {
  parent: server
  name: 'ssl_min_protocol_version'
  dependsOn: [ requireTls ] // the resource provider serializes server-level writes
  properties: {
    value: 'TLSv1.2'
    source: 'user-override'
  }
}

resource allowAzure 'Microsoft.DBforPostgreSQL/flexibleServers/firewallRules@2024-08-01' = {
  parent: server
  name: 'AllowAllAzureServicesAndResourcesWithinAzureIps'
  dependsOn: [ minTls ]
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource database 'Microsoft.DBforPostgreSQL/flexibleServers/databases@2024-08-01' = {
  parent: server
  name: databaseName
  dependsOn: [ allowAzure ]
  properties: {
    charset: 'UTF8'
    collation: 'en_US.utf8'
  }
}

resource passwordSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (setPassword) {
  parent: vault
  name: 'pg-admin-password'
  properties: {
    value: adminPassword
    contentType: 'text/plain'
  }
}

// Full connection string (BLU-003 §10 ConnectionStrings__Headroom); the Container App
// references this secret by URI (A-022).
resource connectionSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (setPassword) {
  parent: vault
  name: connectionSecretName
  properties: {
    value: 'Host=${server.properties.fullyQualifiedDomainName};Port=5432;Database=${databaseName};Username=${adminLogin};Password=${adminPassword};Ssl Mode=Require'
    contentType: 'text/plain'
  }
}

output serverName string = server.name
output fqdn string = server.properties.fullyQualifiedDomainName
output databaseName string = database.name
output connectionSecretUri string = '${vault.properties.vaultUri}secrets/${connectionSecretName}'
