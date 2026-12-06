# Setup

Bootstrap contract: **Bicep provisions → setup configures → runtime consumes.**

## Prerequisites
- Azure CLI (`az`) and an authenticated session: `az login`
- .NET SDK (projects target **net10.0**)
- Windows PowerShell 5.1 or PowerShell 7+
- Node.js (for the React client)
- Azure permissions on the target subscription: Contributor **and** User Access
  Administrator at the resource-group scope (role assignments arrive in later slices)

Azure authentication is **Entra-only** (`DefaultAzureCredential`) — no API keys,
secrets or connection strings are used for authentication (ADR 007).

## What the minimal baseline provisions
Region **swedencentral**, resource group **`ai-workbench`**:

| Resource | Name |
|---|---|
| Log Analytics workspace | `log-ai-workbench` |
| Application Insights | `appi-ai-workbench` |

AI services (OpenAI/Foundry, AI Search, Cosmos, Document Intelligence, Speech,
Vision, Language) are **not** provisioned here — each is added in the slice that
uses it, with its own RBAC.

## Run the bootstrap
```powershell
.\setup\bootstrap.ps1
```
Optional overrides: `-SubscriptionId`, `-ResourceGroup`, `-Location`.

The script is idempotent: it ensures the resource group, deploys the Bicep
monitoring module, and stores the nonsecret App Insights connection string in the
API's user-secrets (`ApplicationInsights:ConnectionString`).

## Run the app locally (decoupled)
```powershell
dotnet run --project "src/Workbench.Api/Workbench.Api.csproj" --launch-profile https
```
```powershell
npm --prefix "src/Workbench.Client" run dev
```

## Verify
- `GET /health` → `200` — liveness.
- `GET /ready` → `200` with `credentialReady: true` — proves the Entra credential
  can acquire a token. Locally this uses your `az login` identity.
