# Setup

Bootstrap contract: **Bicep provisions → setup configures → runtime consumes.**

## Prerequisites
- Azure CLI (`az`) and an authenticated session: `az login`
- .NET SDK (projects target **net10.0**)
- Windows PowerShell 5.1 or PowerShell 7+
- Node.js (for the React client)
- Azure permissions on the target subscription: Contributor **and** User Access
  Administrator at the resource-group scope (role assignments arrive in later slices)

Azure CLI sign-ins can expire after about four hours (a sign-in frequency policy).
When `az` or the app reports an expired token, run `az login --tenant <your-tenant-id>` again.

Azure authentication is **Entra-only** (`DefaultAzureCredential`) — no API keys,
secrets or connection strings are used for authentication (ADR 007).

## What the minimal baseline provisions
Region **swedencentral**, resource group **`ai-workbench`**:

| Resource | Name |
|---|---|
| Log Analytics workspace | `log-ai-workbench` |
| Application Insights | `appi-ai-workbench` |

The RAG slice (below) adds Storage, Azure AI Foundry and Azure AI Search. The remaining
AI services (Cosmos, Speech, Vision, Language) are **not** provisioned yet — each is added
in the slice that uses it, with its own RBAC.

## RAG slice (Slice 3)
In the same resource group, the RAG slice adds:

| Resource | Name |
|---|---|
| Storage account + `rag-docs` container | `st…` (unique suffix) |
| Azure AI Foundry (AIServices) + `text-embedding-3-small`, `gpt-5-mini` | `aif-ai-workbench` |
| Azure AI Search (Basic, system-assigned identity) | `srch-…` (unique suffix) |
| Role assignments (Search identity + your identity) | — |

After deploying, `bootstrap.ps1` runs the **RAG seed** (`setup/Workbench.Setup`): it uploads
the BMW PDFs to Blob and builds the Azure AI Search integrated-vectorization pipeline
(data source, index, skillset, indexer), then runs the indexer. See the
[RAG walkthrough](../README.md#how-the-rag-slice-works) for how it works.

## AI Search Lab slice (Slice 4)
No new Azure resources: it reuses the Storage account, Azure AI Search and Azure AI Foundry.
The **reviews seed** uploads `samples/ai-search-synthetic/ai-search-reviews.json` to a `reviews`
container and builds the data source, index (`reviews-index`), skillset (V3 Sentiment +
embeddings) and indexer, then runs the indexer. The index and indexer are **dropped and
recreated only with `-Rebuild`**. A normal seed does not upload an unchanged file again, and the
indexer skips what it has already processed.

## Run the bootstrap
```powershell
.\setup\bootstrap.ps1
```
Without `-SubscriptionId` the script uses the subscription `az` is currently set to
(`az account show`). Optional overrides: `-SubscriptionId`, `-ResourceGroup`, `-Location`, `-PrincipalId`.

Choose what to seed with `-Seed` (`all` is the default):
```powershell
.\setup\bootstrap.ps1 -Seed rag       # BMW PDFs only
.\setup\bootstrap.ps1 -Seed reviews   # AI Search Lab reviews only
.\setup\bootstrap.ps1 -Seed reviews -Rebuild   # drop and recreate first (after changing fields)
```

The script ensures the resource group, deploys the Bicep (monitoring + the RAG slice), stores
the nonsecret endpoints in the API's user-secrets, and runs the selected seeds. Re-running
converges without duplicate data or destructive changes; only `-Rebuild` drops anything.

The seeds **fail loudly**: if the indexer ends with anything but success, reports failed items,
or the index has the wrong number of documents, the script stops and prints the first errors.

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
