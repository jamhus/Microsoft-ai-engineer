#requires -Version 5.1
<#
.SYNOPSIS
  Idempotent bootstrap for the AI-103 Workbench baseline infrastructure.

.DESCRIPTION
  Bicep provisions -> setup configures -> runtime consumes.
  This script (minimal slice) ensures the resource group and deploys the
  monitoring baseline (Log Analytics + Application Insights), then wires the
  nonsecret App Insights connection string into the API via user-secrets.
  Re-running converges without duplicate data or destructive changes.
  Runs on Windows PowerShell 5.1 and PowerShell 7+.

.NOTES
  Requires: Azure CLI (az), .NET SDK, an authenticated 'az login'.
  Azure authentication is Entra-only (ADR 007) — no keys or secrets.
#>
[CmdletBinding()]
param(
    [string]$SubscriptionId = '',   # empty = the subscription 'az' is currently set to
    [string]$ResourceGroup  = 'ai-workbench',
    [string]$Location       = 'swedencentral',
    [ValidateSet('all', 'rag', 'reviews', 'analyzer', 'agent', 'none')]   # 'none' = deploy infra/RBAC only, no seeding
    [string]$Seed           = 'none',
    [string]$PrincipalId    = '',
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$bicep    = Join-Path $repoRoot 'infra/main.bicep'
$params   = Join-Path $repoRoot 'infra/parameters/dev.bicepparam'
$apiProj   = Join-Path $repoRoot 'src/Workbench.Api/Workbench.Api.csproj'
$setupProj = Join-Path $repoRoot 'setup/Workbench.Setup/Workbench.Setup.csproj'
$ragDocsPath = Join-Path $repoRoot 'samples/rag-docs'
$reviewsPath = Join-Path $repoRoot 'samples/ai-search-synthetic/ai-search-reviews.json'

Write-Host "==> Checking Azure CLI sign-in..." -ForegroundColor Cyan
$null = az account show -o none 2>$null
if ($LASTEXITCODE -ne 0) { throw "Not signed in to Azure. Run 'az login' first." }

if (-not $SubscriptionId) {
    $SubscriptionId = "$(az account show --query id -o tsv)".Trim()
    if ($LASTEXITCODE -ne 0 -or -not $SubscriptionId) {
        throw "Could not read the active subscription. Pass -SubscriptionId <id>."
    }
    Write-Host "==> No -SubscriptionId given; using the active subscription $SubscriptionId" -ForegroundColor Yellow
}

Write-Host "==> Selecting subscription $SubscriptionId" -ForegroundColor Cyan
az account set --subscription $SubscriptionId
if ($LASTEXITCODE -ne 0) { throw "Could not select subscription $SubscriptionId." }

Write-Host "==> Ensuring resource group '$ResourceGroup' in $Location" -ForegroundColor Cyan
az group create --name $ResourceGroup --location $Location --only-show-errors | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Resource group create failed." }

Write-Host "==> Resolving signed-in principal object id" -ForegroundColor Cyan
if (-not $PrincipalId) {
    # Read the object id (oid) from the ARM access token instead of calling
    # Microsoft Graph (az ad signed-in-user), which Conditional Access may block
    # on unmanaged devices. ARM token issuance is what the app already relies on.
    $armToken = az account get-access-token --query accessToken -o tsv
    if ($LASTEXITCODE -ne 0 -or -not $armToken) { throw "Could not acquire an ARM access token. Run 'az login' first." }
    $payload = $armToken.Split('.')[1].Replace('-', '+').Replace('_', '/')
    switch ($payload.Length % 4) { 2 { $payload += '==' } 3 { $payload += '=' } }
    $claims = [System.Text.Encoding]::UTF8.GetString([System.Convert]::FromBase64String($payload)) | ConvertFrom-Json
    $PrincipalId = $claims.oid
}
if (-not $PrincipalId) {
    throw "Could not resolve principal object id. Pass it explicitly: .\setup\bootstrap.ps1 -PrincipalId <your-object-id>"
}
$principalId = $PrincipalId

Write-Host "==> Deploying infrastructure (Bicep)" -ForegroundColor Cyan
$outputsJson = az deployment group create `
    --resource-group $ResourceGroup `
    --template-file $bicep `
    --parameters $params `
    --parameters principalId=$principalId `
    --query properties.outputs -o json
if ($LASTEXITCODE -ne 0) { throw "Bicep deployment failed." }

$outputs = $outputsJson | ConvertFrom-Json
$connectionString = $outputs.appInsightsConnectionString.value
if (-not $connectionString) { throw "Deployment did not return appInsightsConnectionString." }

Write-Host "==> Storing App Insights connection string in API user-secrets" -ForegroundColor Cyan
dotnet user-secrets set "ApplicationInsights:ConnectionString" $connectionString --project $apiProj | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Failed to store user-secret." }

Write-Host "==> Storing RAG (nonsecret) endpoints in API user-secrets" -ForegroundColor Cyan
# All values below are nonsecret service endpoints/names; auth stays Entra-only (ADR 007).
dotnet user-secrets set "Rag:SearchEndpoint"      $outputs.searchEndpoint.value         --project $apiProj | Out-Null
dotnet user-secrets set "Rag:SearchIndexName"     'rag-index'                           --project $apiProj | Out-Null
dotnet user-secrets set "Rag:FoundryEndpoint"     $outputs.foundryEndpoint.value        --project $apiProj | Out-Null
dotnet user-secrets set "Rag:EmbeddingDeployment" $outputs.embeddingDeploymentName.value --project $apiProj | Out-Null
dotnet user-secrets set "Rag:ChatDeployment"      $outputs.chatDeploymentName.value     --project $apiProj | Out-Null
dotnet user-secrets set "Rag:BlobEndpoint"        $outputs.blobEndpoint.value           --project $apiProj | Out-Null
dotnet user-secrets set "Rag:StorageAccount"      $outputs.storageName.value            --project $apiProj | Out-Null
dotnet user-secrets set "Rag:ContainerName"       $outputs.ragContainerName.value       --project $apiProj | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Failed to store RAG endpoint user-secrets." }

Write-Host "==> Storing AI Search Lab (nonsecret) endpoints in API user-secrets" -ForegroundColor Cyan
dotnet user-secrets set "AiSearch:SearchEndpoint"        $outputs.searchEndpoint.value --project $apiProj | Out-Null
dotnet user-secrets set "AiSearch:SearchIndexName"       'reviews-index'                --project $apiProj | Out-Null
dotnet user-secrets set "AiSearch:SemanticConfiguration" 'reviews-semantic'             --project $apiProj | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Failed to store AI Search Lab user-secrets." }

Write-Host "==> Storing invoice (Cosmos) endpoint in API user-secrets" -ForegroundColor Cyan
dotnet user-secrets set "Invoices:CosmosEndpoint"  $outputs.cosmosEndpoint.value       --project $apiProj | Out-Null
dotnet user-secrets set "Invoices:CosmosDatabase"  $outputs.cosmosDatabaseName.value   --project $apiProj | Out-Null
dotnet user-secrets set "Invoices:CosmosContainer" $outputs.cosmosContainerName.value  --project $apiProj | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Failed to store invoice user-secrets." }

Write-Host "==> Storing Image Studio (nonsecret) deployment name in API user-secrets" -ForegroundColor Cyan
dotnet user-secrets set "Images:Deployment" $outputs.imageDeploymentName.value --project $apiProj | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Failed to store Image Studio user-secrets." }

Write-Host "==> Storing Developer Assistant (nonsecret) project endpoint in API user-secrets" -ForegroundColor Cyan
dotnet user-secrets set "GenerativeAi:ProjectEndpoint" $outputs.projectEndpoint.value --project $apiProj | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Failed to store Developer Assistant user-secrets." }

# Shared by both seed blocks below; each is gated by -Seed so re-running one slice's
# seed does not re-index the other (e.g. -Seed reviews leaves the BMW index alone).
# A normal run is non-destructive; -Rebuild drops and recreates the indexes (schema changes).
$rebuildFlag = if ($Rebuild) { 'true' } else { 'false' }
$storageResourceId = "/subscriptions/$SubscriptionId/resourceGroups/$ResourceGroup/providers/Microsoft.Storage/storageAccounts/$($outputs.storageName.value)"

if ($Seed -in @('all', 'rag')) {
    Write-Host "==> Seeding RAG index (upload PDFs + integrated vectorization)" -ForegroundColor Cyan
    dotnet run --project $setupProj -- `
        --seed                 rag `
        --search-endpoint      $outputs.searchEndpoint.value `
        --foundry-endpoint     $outputs.foundryEndpoint.value `
        --embedding-deployment $outputs.embeddingDeploymentName.value `
        --blob-endpoint        $outputs.blobEndpoint.value `
        --storage-resource-id  $storageResourceId `
        --container            $outputs.ragContainerName.value `
        --index-name           'rag-index' `
        --rag-docs-path        $ragDocsPath `
        --rebuild              $rebuildFlag
    if ($LASTEXITCODE -ne 0) { throw "RAG seed failed." }
}
else {
    Write-Host "==> Skipping RAG seed (-Seed $Seed)" -ForegroundColor DarkGray
}

if ($Seed -in @('all', 'reviews')) {
    Write-Host "==> Seeding reviews index (tourist reviews + sentiment + vectors)" -ForegroundColor Cyan
    dotnet run --project $setupProj -- `
        --seed                 reviews `
        --search-endpoint      $outputs.searchEndpoint.value `
        --foundry-endpoint     $outputs.foundryEndpoint.value `
        --embedding-deployment $outputs.embeddingDeploymentName.value `
        --blob-endpoint        $outputs.blobEndpoint.value `
        --storage-resource-id  $storageResourceId `
        --reviews-path         $reviewsPath `
        --rebuild              $rebuildFlag
    if ($LASTEXITCODE -ne 0) { throw "Reviews seed failed." }
}
else {
    Write-Host "==> Skipping reviews seed (-Seed $Seed)" -ForegroundColor DarkGray
}

if ($Seed -in @('all', 'analyzer')) {
    Write-Host "==> Creating the image analyzer (Content Understanding)" -ForegroundColor Cyan
    dotnet run --project $setupProj -- `
        --seed             analyzer `
        --foundry-endpoint $outputs.foundryEndpoint.value `
        --chat-deployment  $outputs.chatDeploymentName.value
    if ($LASTEXITCODE -ne 0) { throw "Image analyzer creation failed." }
}
else {
    Write-Host "==> Skipping image analyzer (-Seed $Seed)" -ForegroundColor DarkGray
}

if ($Seed -in @('all', 'agent')) {
    Write-Host "==> Creating the Developer Assistant agent (Foundry Agent Service)" -ForegroundColor Cyan
    dotnet run --project $setupProj -- `
        --seed             agent `
        --project-endpoint $outputs.projectEndpoint.value `
        --chat-deployment  $outputs.chatDeploymentName.value
    if ($LASTEXITCODE -ne 0) { throw "Agent creation failed." }
}
else {
    Write-Host "==> Skipping agent (-Seed $Seed)" -ForegroundColor DarkGray
}

Write-Host ""
Write-Host "Bootstrap complete." -ForegroundColor Green
Write-Host "  Resource group : $ResourceGroup ($Location)"
Write-Host "  Verify readiness after starting the API:  GET /ready  (should return 200)"
