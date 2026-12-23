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

@description('Object id of the developer/deployer principal that receives data-plane roles. Resolved and passed by bootstrap.ps1; never stored in the repo.')
param principalId string = ''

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

// --- Slice 3 (RAG) ---------------------------------------------------------
module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: {
    location: location
    baseName: baseName
    tags: tags
  }
}

module foundry 'modules/foundry.bicep' = {
  name: 'foundry'
  params: {
    location: location
    baseName: baseName
    tags: tags
  }
}

module search 'modules/search.bicep' = {
  name: 'search'
  params: {
    location: location
    baseName: baseName
    tags: tags
  }
}

// --- Slice 5 (Content / invoices) ------------------------------------------
module cosmos 'modules/cosmos.bicep' = {
  name: 'cosmos'
  params: {
    location: location
    baseName: baseName
    tags: tags
  }
}

module rbac 'modules/rbac.bicep' = {
  name: 'rbac'
  params: {
    cosmosName: cosmos.outputs.cosmosName
    storageName: storage.outputs.storageName
    foundryName: foundry.outputs.foundryName
    searchName: search.outputs.searchName
    searchPrincipalId: search.outputs.searchPrincipalId
    projectPrincipalId: foundry.outputs.projectPrincipalId
    principalId: principalId
  }
}

@description('Application Insights connection string (nonsecret) consumed by the API.')
output appInsightsConnectionString string = monitoring.outputs.appInsightsConnectionString

@description('Log Analytics workspace resource id.')
output logAnalyticsWorkspaceId string = monitoring.outputs.logAnalyticsWorkspaceId

// --- Slice 3 (RAG) outputs — nonsecret endpoints consumed by setup + API ---
@description('AI Search service endpoint.')
output searchEndpoint string = search.outputs.searchEndpoint

@description('AI Search service name.')
output searchName string = search.outputs.searchName

@description('Azure AI Foundry endpoint.')
output foundryEndpoint string = foundry.outputs.foundryEndpoint

@description('Embedding model deployment name.')
output embeddingDeploymentName string = foundry.outputs.embeddingDeploymentName

@description('Chat model deployment name.')
output chatDeploymentName string = foundry.outputs.chatDeploymentName

@description('Image model deployment name (Image Studio).')
output imageDeploymentName string = foundry.outputs.imageDeploymentName

@description('Foundry project endpoint (Agent Service).')
output projectEndpoint string = foundry.outputs.projectEndpoint

@description('Blob endpoint of the RAG storage account.')
output blobEndpoint string = storage.outputs.blobEndpoint

@description('Storage account name.')
output storageName string = storage.outputs.storageName

@description('Blob container holding the RAG source documents.')
output ragContainerName string = storage.outputs.containerName

// --- Slice 5 outputs — nonsecret ---
@description('Cosmos DB account endpoint.')
output cosmosEndpoint string = cosmos.outputs.cosmosEndpoint

@description('Cosmos database name.')
output cosmosDatabaseName string = cosmos.outputs.databaseName

@description('Cosmos container name for invoices.')
output cosmosContainerName string = cosmos.outputs.containerName
