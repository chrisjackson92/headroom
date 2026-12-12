// Container Apps Jobs (cron), one per GOV-008 §8 job. Each runs `dotnet /app/jobs/Headroom.Jobs.dll <job-name>`
// from the same image as the API. A Postgres advisory lock prevents overlapping runs, so parallelism is 1.
param location string
param tags object
param environmentId string
param identityId string
param identityClientId string
param image string
param env array
param secrets array
param secretEnv array

@description('Jobs to create: [{ name, cron }] (cron is UTC).')
param jobs array

param cpu string = '0.25'
param memory string = '0.5Gi'

resource job 'Microsoft.App/jobs@2024-03-01' = [for j in jobs: {
  name: 'job-headroom-${j.name}'
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identityId}': {}
    }
  }
  properties: {
    environmentId: environmentId
    workloadProfileName: 'Consumption'
    configuration: {
      triggerType: 'Schedule'
      replicaTimeout: 1800
      replicaRetryLimit: 0 // jobs are idempotent (GOV-004); the next tick is the retry
      scheduleTriggerConfig: {
        cronExpression: j.cron
        parallelism: 1
        replicaCompletionCount: 1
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
          name: 'job'
          image: image
          command: [ 'dotnet' ]
          args: [ '/app/jobs/Headroom.Jobs.dll', j.name ]
          resources: {
            cpu: json(cpu)
            memory: memory
          }
          env: concat(
            [
              {
                name: 'AZURE_CLIENT_ID'
                value: identityClientId
              }
            ],
            env,
            secretEnv
          )
        }
      ]
    }
  }
}]

output names array = [for (j, i) in jobs: job[i].name]
