@description('Azure region for the storage account.')
param location string

@description('Base name appended to each resource prefix.')
param baseName string

@description('Tags applied to every resource.')
param tags object

@description('Blob container that holds the RAG source documents.')
param containerName string = 'rag-docs'

// Storage account names: 3-24 chars, lowercase letters/digits only, globally unique.
var storageName = 'st${take(replace(baseName, '-', ''), 11)}${take(uniqueString(resourceGroup().id), 8)}'

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageName
  location: location
  tags: tags
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
    allowBlobPublicAccess: false
    // Entra-only: no account keys, data-plane access is RBAC (ADR 007 / 027).
    allowSharedKeyAccess: false
    publicNetworkAccess: 'Enabled'
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
}

resource container 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobService
  name: containerName
  properties: {
    publicAccess: 'None'
  }
}

output storageName string = storage.name
output storageId string = storage.id
output blobEndpoint string = storage.properties.primaryEndpoints.blob
output containerName string = container.name
