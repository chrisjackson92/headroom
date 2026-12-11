// Headroom API Container App (A-022). One image serves the API and the SPA (GOV-008 §10).
// Secrets are Key Vault references resolved by the user-assigned managed identity; no secret value is here.
param name string
param location string
param tags object
param environmentId string
param identityId string
param identityClientId string

@description('Full image reference, ideally pinned by digest: ghcr.io/<owner>/headroom@sha256:...')
param image string

@description('Plain environment variables (BLU-003 §10 app settings).')
param env array

@description('Key Vault-backed secrets: [{ name, keyVaultUrl }]. Surfaced as env vars through secretEnv.')
param secrets array

@description('Env vars sourced from secrets: [{ name, secretRef }].')
param secretEnv array

param cpu string = '0.5'
param memory string = '1Gi'
param minReplicas int = 0
param maxReplicas int = 2

resource app 'Microsoft.App/containerApps@2024-03-01' = {
  name: name
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identityId}': {}
    }
  }
  properties: {
    managedEnvironmentId: environmentId
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
        allowInsecure: false // HTTPS only (GOV-008 §10)
      }
      secrets: [for s in secrets: {
        name: s.name
        keyVaultUrl: s.keyVaultUrl
        identity: identityId
      }]
    }
    template: {
      containers: [
        {
          name: 'api'
          image: image
          resources: {
            cpu: json(cpu)
            memory: memory
          }
          env: concat(
            [
              {
                name: 'AZURE_CLIENT_ID' // selects the user-assigned identity for DefaultAzureCredential (Key Vault KEK)
                value: identityClientId
              }
            ],
            env,
            secretEnv
          )
          probes: [
            {
              type: 'Liveness'
              httpGet: {
                path: '/health/live'
                port: 8080
              }
              periodSeconds: 30
            }
            {
              type: 'Readiness'
              httpGet: {
                path: '/health/ready'
                port: 8080
              }
              periodSeconds: 10
            }
          ]
        }
      ]
      scale: {
        minReplicas: minReplicas
        maxReplicas: maxReplicas
        rules: [
          {
            name: 'http'
            http: {
              metadata: {
                concurrentRequests: '30'
              }
            }
          }
        ]
      }
    }
  }
}

output name string = app.name
output fqdn string = app.properties.configuration.ingress.fqdn
