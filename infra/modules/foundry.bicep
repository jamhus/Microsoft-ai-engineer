@description('Azure region for the Foundry (AIServices) account.')
param location string

@description('Base name appended to each resource prefix.')
param baseName string

@description('Tags applied to every resource.')
param tags object

// --- Embedding model (used by the AI Search skillset + query vectorizer) ---
param embeddingDeploymentName string = 'text-embedding-3-small'
param embeddingModelName string = 'text-embedding-3-small'
param embeddingModelVersion string = '1'
param embeddingSku string = 'GlobalStandard'
param embeddingCapacity int = 50

// --- Chat model (used by the RAG runtime to generate grounded answers) ---
param chatDeploymentName string = 'gpt-5-mini'
param chatModelName string = 'gpt-5-mini'
param chatModelVersion string = '2025-08-07'
param chatSku string = 'GlobalStandard'
param chatCapacity int = 30

// --- Image model (Image Studio: environment change) ---
param imageDeploymentName string = 'gpt-image-2'
param imageModelName string = 'gpt-image-2'
param imageModelVersion string = '2026-04-21'
param imageSku string = 'GlobalStandard'
param imageCapacity int = 2

var foundryName = 'aif-${baseName}'

resource foundry 'Microsoft.CognitiveServices/accounts@2025-06-01' = {
  name: foundryName
  location: location
  tags: tags
  kind: 'AIServices'
  sku: {
    name: 'S0'
  }
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    // customSubDomainName is required for Entra (AAD) token authentication.
    customSubDomainName: toLower('${foundryName}-${take(uniqueString(resourceGroup().id), 6)}')
    // Entra-only: no API keys (ADR 007).
    disableLocalAuth: true
    publicNetworkAccess: 'Enabled'
    // Required for Foundry projects (Agent Service).
    allowProjectManagement: true
  }
}

resource embeddingDeployment 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  parent: foundry
  name: embeddingDeploymentName
  sku: {
    name: embeddingSku
    capacity: embeddingCapacity
  }
  properties: {
    model: {
      format: 'OpenAI'
      name: embeddingModelName
      version: embeddingModelVersion
    }
  }
}

// Deployments on a single account must be created serially.
resource chatDeployment 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  parent: foundry
  name: chatDeploymentName
  dependsOn: [
    embeddingDeployment
  ]
  sku: {
    name: chatSku
    capacity: chatCapacity
  }
  properties: {
    model: {
      format: 'OpenAI'
      name: chatModelName
      version: chatModelVersion
    }
  }
}

resource imageDeployment 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  parent: foundry
  name: imageDeploymentName
  dependsOn: [
    chatDeployment
  ]
  sku: {
    name: imageSku
    capacity: imageCapacity
  }
  properties: {
    model: {
      format: 'OpenAI'
      name: imageModelName
      version: imageModelVersion
    }
  }
}

// The project that Agent Service runs in (Developer Assistant, ADR 040). Created last: changes on one
// account must be serial.
resource project 'Microsoft.CognitiveServices/accounts/projects@2025-06-01' = {
  parent: foundry
  name: 'workbench'
  location: location
  tags: tags
  dependsOn: [
    imageDeployment
  ]
  identity: {
    type: 'SystemAssigned'
  }
  properties: {}
}

output foundryName string = foundry.name
output foundryId string = foundry.id
output foundryEndpoint string = foundry.properties.endpoint
output embeddingDeploymentName string = embeddingDeployment.name
output chatDeploymentName string = chatDeployment.name
output imageDeploymentName string = imageDeployment.name
output projectEndpoint string = project.properties.endpoints['AI Foundry API']
output projectPrincipalId string = project.identity.principalId
