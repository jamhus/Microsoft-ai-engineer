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
    [string]$SubscriptionId = '0ad7156d-4b06-4b69-b6f3-4b5d990dd024',
    [string]$ResourceGroup  = 'ai-workbench',
    [string]$Location       = 'swedencentral'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$bicep    = Join-Path $repoRoot 'infra/main.bicep'
$params   = Join-Path $repoRoot 'infra/parameters/dev.bicepparam'
$apiProj  = Join-Path $repoRoot 'src/Workbench.Api/Workbench.Api.csproj'

Write-Host "==> Checking Azure CLI sign-in..." -ForegroundColor Cyan
$null = az account show -o none 2>$null
if ($LASTEXITCODE -ne 0) { throw "Not signed in to Azure. Run 'az login' first." }

Write-Host "==> Selecting subscription $SubscriptionId" -ForegroundColor Cyan
az account set --subscription $SubscriptionId
if ($LASTEXITCODE -ne 0) { throw "Could not select subscription $SubscriptionId." }

Write-Host "==> Ensuring resource group '$ResourceGroup' in $Location" -ForegroundColor Cyan
az group create --name $ResourceGroup --location $Location --only-show-errors | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Resource group create failed." }

Write-Host "==> Deploying monitoring baseline (Bicep)" -ForegroundColor Cyan
$outputsJson = az deployment group create `
    --resource-group $ResourceGroup `
    --template-file $bicep `
    --parameters $params `
    --query properties.outputs -o json
if ($LASTEXITCODE -ne 0) { throw "Bicep deployment failed." }

$outputs = $outputsJson | ConvertFrom-Json
$connectionString = $outputs.appInsightsConnectionString.value
if (-not $connectionString) { throw "Deployment did not return appInsightsConnectionString." }

Write-Host "==> Storing App Insights connection string in API user-secrets" -ForegroundColor Cyan
dotnet user-secrets set "ApplicationInsights:ConnectionString" $connectionString --project $apiProj | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Failed to store user-secret." }

Write-Host ""
Write-Host "Bootstrap complete." -ForegroundColor Green
Write-Host "  Resource group : $ResourceGroup ($Location)"
Write-Host "  Verify readiness after starting the API:  GET /ready  (should return 200)"
