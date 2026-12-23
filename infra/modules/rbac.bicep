// All RAG data-plane role assignments, Entra-only (ADR 007 / 027).
// Scoped per target resource so least-privilege stays explicit and reviewable.

@description('Storage account name to grant blob data-plane access on.')
param storageName string

@description('Foundry (AIServices) account name to grant OpenAI access on.')
param foundryName string

@description('AI Search service name to grant search data-plane access on.')
param searchName string

@description('Cosmos DB account name to grant SQL data-plane access on.')
param cosmosName string

@description('Principal id of the AI Search service system-assigned managed identity.')
param searchPrincipalId string

@description('Principal id of the Foundry project system-assigned managed identity.')
param projectPrincipalId string

@description('Object id of the developer/deployer principal (local dev identity).')
param principalId string

// Built-in role definition ids
var storageBlobDataReader = '2a2b9908-6ea1-4ae2-8e65-a410df84e7d1'
var storageBlobDataContributor = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'
var cognitiveServicesOpenAIUser = '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'
var searchServiceContributor = '7ca78c08-252a-4471-8644-bb5ff32d4ba0'
var searchIndexDataReader = '1407120a-92aa-4202-b7e9-c0e197c71c8f'
var foundryUser = '53ca6127-db72-4b80-b1b0-d745d6d5456d' // previously named Azure AI User
var cognitiveServicesUser = 'a97b65f3-24c7-4388-baec-2e87135dc908'

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: storageName
}

resource foundry 'Microsoft.CognitiveServices/accounts@2024-10-01' existing = {
  name: foundryName
}

resource search 'Microsoft.Search/searchServices@2023-11-01' existing = {
  name: searchName
}

resource cosmos 'Microsoft.DocumentDB/databaseAccounts@2024-11-15' existing = {
  name: cosmosName
}

// --- AI Search managed identity ---

// Read the source PDFs from Blob (indexer document cracking).
resource searchBlobReader 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(storage.id, searchPrincipalId, storageBlobDataReader)
  scope: storage
  properties: {
    principalId: searchPrincipalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageBlobDataReader)
    principalType: 'ServicePrincipal'
  }
}

// Call the embedding model (skillset + query vectorizer).
resource searchOpenAIUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(foundry.id, searchPrincipalId, cognitiveServicesOpenAIUser)
  scope: foundry
  properties: {
    principalId: searchPrincipalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', cognitiveServicesOpenAIUser)
    principalType: 'ServicePrincipal'
  }
}

// Call Document Intelligence (Document Layout skill) for page-aware chunking.
resource searchCogSvcUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(foundry.id, searchPrincipalId, cognitiveServicesUser)
  scope: foundry
  properties: {
    principalId: searchPrincipalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', cognitiveServicesUser)
    principalType: 'ServicePrincipal'
  }
}

// --- Foundry project managed identity ---

// Run agents (Agent Service).
resource projectFoundryUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(foundry.id, projectPrincipalId, foundryUser)
  scope: foundry
  properties: {
    principalId: projectPrincipalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', foundryUser)
    principalType: 'ServicePrincipal'
  }
}

// --- Developer / deployer principal (local dev; managed identity when hosted) ---

// Upload the PDFs at seed time.
resource devBlobContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(storage.id, principalId, storageBlobDataContributor)
  scope: storage
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageBlobDataContributor)
    principalType: 'User'
  }
}

// Create the data source, index, skillset and indexer.
resource devSearchContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(search.id, principalId, searchServiceContributor)
  scope: search
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', searchServiceContributor)
    principalType: 'User'
  }
}

// Query the index at runtime.
resource devSearchIndexReader 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(search.id, principalId, searchIndexDataReader)
  scope: search
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', searchIndexDataReader)
    principalType: 'User'
  }
}

// Call Document Intelligence (prebuilt-invoice) via the Foundry resource — Slice 5.
resource devCogSvcUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(foundry.id, principalId, cognitiveServicesUser)
  scope: foundry
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', cognitiveServicesUser)
    principalType: 'User'
  }
}

// Call the chat model at runtime.
resource devOpenAIUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(foundry.id, principalId, cognitiveServicesOpenAIUser)
  scope: foundry
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', cognitiveServicesOpenAIUser)
    principalType: 'User'
  }
}

// Create the agent (setup) and talk to it (runtime).
resource devFoundryUser 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(principalId)) {
  name: guid(foundry.id, principalId, foundryUser)
  scope: foundry
  properties: {
    principalId: principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', foundryUser)
    principalType: 'User'
  }
}

// Read/write invoice documents at runtime. Cosmos data-plane access is NOT covered by ordinary
// Azure RBAC roles: it needs a Cosmos SQL role assignment (built-in Data Contributor).
var cosmosDataContributor = '00000000-0000-0000-0000-000000000002'

resource devCosmosDataContributor 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-11-15' = if (!empty(principalId)) {
  parent: cosmos
  name: guid(cosmos.id, principalId, cosmosDataContributor)
  properties: {
    principalId: principalId
    roleDefinitionId: '${cosmos.id}/sqlRoleDefinitions/${cosmosDataContributor}'
    scope: cosmos.id
  }
}
