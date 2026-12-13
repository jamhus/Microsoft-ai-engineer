@description('Azure region for the Cosmos DB account.')
param location string

@description('Base name appended to each resource prefix.')
param baseName string

@description('Tags applied to every resource.')
param tags object

@description('Cosmos database that holds the structured invoices.')
param databaseName string = 'workbench'

@description('Container holding one document per invoice (ADR 013/015: invoices only).')
param containerName string = 'invoices'

// Account names: 3-44 chars, lowercase letters/digits/hyphens, globally unique.
var accountName = 'cosmos-${take(baseName, 20)}-${take(uniqueString(resourceGroup().id), 6)}'

resource account 'Microsoft.DocumentDB/databaseAccounts@2024-11-15' = {
  name: accountName
  location: location
  tags: tags
  kind: 'GlobalDocumentDB'
  properties: {
    databaseAccountOfferType: 'Standard'
    // Entra-only: no account keys; data-plane access is Cosmos SQL RBAC (ADR 007 / 028).
    disableLocalAuth: true
    consistencyPolicy: {
      defaultConsistencyLevel: 'Session'
    }
    locations: [
      {
        locationName: location
        failoverPriority: 0
        isZoneRedundant: false
      }
    ]
    // Serverless: pay per request, no provisioned throughput for a demo workload.
    capabilities: [
      {
        name: 'EnableServerless'
      }
    ]
    minimalTlsVersion: 'Tls12'
    publicNetworkAccess: 'Enabled'
  }
}

resource database 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2024-11-15' = {
  parent: account
  name: databaseName
  properties: {
    resource: {
      id: databaseName
    }
  }
}

// Partition key /id: the id is derived from payment account + OCR (ADR 014), so a Create
// (not upsert) of an existing id returns 409 = duplicate, enforced by Cosmos itself.
resource container 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2024-11-15' = {
  parent: database
  name: containerName
  properties: {
    resource: {
      id: containerName
      partitionKey: {
        paths: [
          '/id'
        ]
        kind: 'Hash'
        version: 2
      }
    }
  }
}

output cosmosName string = account.name
output cosmosEndpoint string = account.properties.documentEndpoint
output databaseName string = database.name
output containerName string = container.name
