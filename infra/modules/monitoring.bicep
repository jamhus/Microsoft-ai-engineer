@description('Azure region for the monitoring resources.')
param location string

@description('Base name appended to each resource prefix.')
param baseName string

@description('Tags applied to every resource.')
param tags object

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'log-${baseName}'
  location: location
  tags: tags
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'appi-${baseName}'
  location: location
  tags: tags
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalytics.id
  }
}

@description('Nonsecret connection string used by the API for telemetry.')
output appInsightsConnectionString string = appInsights.properties.ConnectionString

output logAnalyticsWorkspaceId string = logAnalytics.id
