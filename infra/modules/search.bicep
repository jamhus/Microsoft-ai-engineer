@description('Azure region for the AI Search service.')
param location string

@description('Base name appended to each resource prefix.')
param baseName string

@description('Tags applied to every resource.')
param tags object

@description('Search SKU. Basic is the minimum for integrated vectorization + managed identity.')
param sku string = 'basic'

var searchName = 'srch-${baseName}-${take(uniqueString(resourceGroup().id), 6)}'

resource search 'Microsoft.Search/searchServices@2023-11-01' = {
  name: searchName
  location: location
  tags: tags
  sku: {
    name: sku
  }
  // The indexer, skillset and query-vectorizer act as this managed identity
  // against Storage (read PDFs) and Foundry (embed) — see modules/rbac.bicep.
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    replicaCount: 1
    partitionCount: 1
    hostingMode: 'default'
    // RBAC-only data plane: no admin/query keys (ADR 007 / 027).
    disableLocalAuth: true
    // Semantic reranking for RAG (ADR 025); free tier allows limited queries/month.
    semanticSearch: 'free'
    publicNetworkAccess: 'enabled'
  }
}

output searchName string = search.name
output searchId string = search.id
output searchEndpoint string = 'https://${search.name}.search.windows.net'
output searchPrincipalId string = search.identity.principalId
