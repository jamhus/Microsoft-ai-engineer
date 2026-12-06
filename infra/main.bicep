targetScope = 'resourceGroup'

@description('Azure region for all resources.')
param location string = resourceGroup().location

@description('Base name appended to each resource prefix (e.g. appi-<baseName>).')
param baseName string = 'ai-workbench'

@description('Tags applied to every resource.')
param tags object = {
  project: 'ai-engineer-workbench'
  env: 'dev'
}

// Minimal baseline: monitoring only. Each later slice adds its own
// service module + RBAC on top of this.
module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    location: location
    baseName: baseName
    tags: tags
  }
}

@description('Application Insights connection string (nonsecret) consumed by the API.')
output appInsightsConnectionString string = monitoring.outputs.appInsightsConnectionString

@description('Log Analytics workspace resource id.')
output logAnalyticsWorkspaceId string = monitoring.outputs.logAnalyticsWorkspaceId
