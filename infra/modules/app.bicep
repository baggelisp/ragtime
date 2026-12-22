param location string
param name string
param environmentId string
param image string
param identityId string
param identityClientId string
param openAiEndpoint string
param chatDeploymentName string
param embeddingDeploymentName string
param sqlServerFqdn string
param databaseName string
param applicationInsightsSecretUri string

var port = 8080
var secretName = 'applicationinsights-connection-string'
// The long timeout covers a database that is resuming from auto-pause.
var connectionString = 'Server=tcp:${sqlServerFqdn},1433;Database=${databaseName};Authentication=Active Directory Managed Identity;User Id=${identityClientId};Encrypt=True;Connection Timeout=60'

resource app 'Microsoft.App/containerApps@2025-07-01' = {
  name: name
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${identityId}': {} }
  }
  properties: {
    managedEnvironmentId: environmentId
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: port
        allowInsecure: false
      }
      secrets: [
        { name: secretName, keyVaultUrl: applicationInsightsSecretUri, identity: identityId }
      ]
    }
    template: {
      containers: [
        {
          name: 'ragtime'
          image: image
          resources: { cpu: json('0.5'), memory: '1Gi' }
          env: [
            { name: 'Ai__Provider', value: 'AzureOpenAI' }
            { name: 'Ai__Endpoint', value: openAiEndpoint }
            { name: 'Ai__ChatModel', value: chatDeploymentName }
            { name: 'Ai__EmbeddingModel', value: embeddingDeploymentName }
            { name: 'ConnectionStrings__ragtime', value: connectionString }
            // Tells DefaultAzureCredential which identity to use.
            { name: 'AZURE_CLIENT_ID', value: identityClientId }
            // The ingress is the one proxy in front of the app.
            { name: 'RateLimits__TrustedProxies', value: '1' }
            // Less text per document than the local default, so that visitors cannot fill the free database.
            { name: 'Documents__MaxExtractedCharacters', value: '200000' }
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', secretRef: secretName }
          ]
          probes: [
            // The app listens only after the database migrations have run.
            {
              type: 'Startup'
              httpGet: { path: '/alive', port: port }
              initialDelaySeconds: 3
              periodSeconds: 15
              failureThreshold: 10
              timeoutSeconds: 3
            }
            {
              type: 'Liveness'
              httpGet: { path: '/alive', port: port }
              periodSeconds: 30
              failureThreshold: 3
              timeoutSeconds: 3
            }
            {
              type: 'Readiness'
              httpGet: { path: '/health', port: port }
              periodSeconds: 10
              failureThreshold: 10
              timeoutSeconds: 5
            }
          ]
        }
      ]
      // One replica at most: rate limits and the ingestion queue live in memory.
      scale: { minReplicas: 0, maxReplicas: 1 }
    }
  }
}

output name string = app.name
output url string = 'https://${app.properties.configuration.ingress.fqdn}'
