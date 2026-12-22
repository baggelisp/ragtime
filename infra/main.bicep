// Everything ragtime needs in Azure, deployed into one resource group. See docs/deploy.md.
targetScope = 'resourceGroup'

@description('Region for every resource. It must offer the chosen models as GlobalStandard deployments.')
param location string = resourceGroup().location

@description('Prefix of every resource name.')
@minLength(3)
@maxLength(12)
param appName string = 'ragtime'

@description('False on the very first deployment, before the image exists and the database user is created.')
param deployApp bool = true

@description('Image to run, for example ghcr.io/owner/ragtime:<commit sha>. Required when deployApp is true.')
param containerImage string = ''

@description('Name shown for the Microsoft Entra administrator of the SQL server.')
param sqlAdminLogin string

@description('Object id of that user or group.')
param sqlAdminObjectId string

@allowed(['User', 'Group'])
param sqlAdminPrincipalType string = 'User'

@description('Where budget alerts go.')
param budgetEmail string

@description('Monthly budget of the resource group, in the billing currency.')
@minValue(1)
param budgetAmount int = 10

@description('First day of the month the budget starts in, as yyyy-MM-01. Keep the same value on later deployments.')
param budgetStartDate string

@description('Most log data accepted per day, in GB.')
param logDailyCapGb string = '0.2'

param chatModelName string = 'gpt-4o-mini'
param chatModelVersion string = '2024-07-18'

@description('Rate limit of the chat deployment, in thousands of tokens per minute.')
param chatModelCapacity int = 30

param embeddingModelName string = 'text-embedding-3-small'
param embeddingModelVersion string = '1'

@description('Rate limit of the embedding deployment, in thousands of tokens per minute.')
param embeddingModelCapacity int = 60

// Globally unique names need a suffix that stays the same across deployments.
var suffix = uniqueString(resourceGroup().id)

resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2024-11-30' = {
  name: 'id-${appName}-${suffix}'
  location: location
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    location: location
    appName: appName
    suffix: suffix
    dailyCapGb: logDailyCapGb
  }
}

module keyVault 'modules/keyvault.bicep' = {
  name: 'keyvault'
  params: {
    location: location
    suffix: suffix
    applicationInsightsName: monitoring.outputs.applicationInsightsName
    readerPrincipalId: identity.properties.principalId
  }
}

module openAi 'modules/openai.bicep' = {
  name: 'openai'
  params: {
    location: location
    name: 'oai-${appName}-${suffix}'
    userPrincipalId: identity.properties.principalId
    chatModelName: chatModelName
    chatModelVersion: chatModelVersion
    chatModelCapacity: chatModelCapacity
    embeddingModelName: embeddingModelName
    embeddingModelVersion: embeddingModelVersion
    embeddingModelCapacity: embeddingModelCapacity
  }
}

module sql 'modules/sql.bicep' = {
  name: 'sql'
  params: {
    location: location
    serverName: 'sql-${appName}-${suffix}'
    databaseName: appName
    adminLogin: sqlAdminLogin
    adminObjectId: sqlAdminObjectId
    adminPrincipalType: sqlAdminPrincipalType
  }
}

module environment 'modules/environment.bicep' = {
  name: 'environment'
  params: {
    location: location
    name: 'cae-${appName}-${suffix}'
    logAnalyticsName: monitoring.outputs.logAnalyticsName
  }
}

module app 'modules/app.bicep' = if (deployApp) {
  name: 'app'
  params: {
    location: location
    name: 'ca-${appName}'
    environmentId: environment.outputs.id
    image: containerImage
    identityId: identity.id
    identityClientId: identity.properties.clientId
    openAiEndpoint: openAi.outputs.endpoint
    chatDeploymentName: openAi.outputs.chatDeploymentName
    embeddingDeploymentName: openAi.outputs.embeddingDeploymentName
    sqlServerFqdn: sql.outputs.serverFqdn
    databaseName: sql.outputs.databaseName
    applicationInsightsSecretUri: keyVault.outputs.applicationInsightsSecretUri
  }
}

module budget 'modules/budget.bicep' = {
  name: 'budget'
  params: {
    name: 'budget-${appName}'
    amount: budgetAmount
    startDate: budgetStartDate
    email: budgetEmail
  }
}

output appUrl string = app.?outputs.url ?? ''
output containerAppName string = app.?outputs.name ?? ''
output identityName string = identity.name
output sqlServerName string = sql.outputs.serverName
output sqlServerFqdn string = sql.outputs.serverFqdn
output databaseName string = sql.outputs.databaseName
