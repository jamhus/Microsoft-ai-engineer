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

The RAG slice (below) adds Storage, Azure AI Foundry and Azure AI Search, and the Content slice
adds Cosmos DB. Document Intelligence, Content Understanding, Speech and Translator reuse the Foundry
resource (no resource of their own), and the Image Studio slice adds one model deployment (`gpt-image-2`).
Each service is added in the slice that uses it, with its own RBAC.

## RAG slice (Slice 3)
In the same resource group, the RAG slice adds:

| Resource | Name |
|---|---|
| Storage account + `rag-docs` container | `st…` (unique suffix) |
| Azure AI Foundry (AIServices) + `text-embedding-3-small`, `gpt-5-mini`, `gpt-image-2` | `aif-ai-workbench` |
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

## Content slice (Slice 5)
One new resource, in the same resource group:

| Resource | Name |
|---|---|
| Cosmos DB for NoSQL (serverless, keys disabled) + database `workbench`, container `invoices` (partition key `/id`) | `cosmos-ai-workbench-…` |

Document Intelligence (`prebuilt-invoice`) and Content Understanding run on the
existing Foundry resource, so no further resource is needed. The deploy adds two roles for your
identity: **Cognitive Services User** on the Foundry resource and the Cosmos **Built-in Data
Contributor** SQL role (ordinary Azure roles do not grant Cosmos data access). Roles take a few
minutes to propagate; a 401 right after a deploy usually means that.

`bootstrap.ps1` writes `Invoices:CosmosEndpoint/CosmosDatabase/CosmosContainer` to user-secrets
(the Document Intelligence and Content Understanding endpoint falls back to `Rag:FoundryEndpoint`).
No seed is needed: run `-Seed none` to deploy without seeding.

**Image analysis** uses a custom Content Understanding analyzer, `workbench_image_safety` (based on
`prebuilt-image`, API version 2025-11-01). `bootstrap.ps1 -Seed analyzer` creates or replaces it from
`setup/Workbench.Setup/image-safety-analyzer.json` and maps the model name `gpt-5-mini` to the existing
chat deployment in the resource's Content Understanding defaults. No new resource, model or role. Run it
again after changing the JSON file. The prepared image is `samples/content understanding/electrician.png`.

To measure how well `prebuilt-invoice` reads the sample invoices (`samples/invoices`):
```powershell
dotnet run --project setup/Workbench.InvoiceEval -- --endpoint <Rag:FoundryEndpoint> --samples samples/invoices
```
Use `--credential cli` to force your `az login` identity. Raw dumps go to `samples/invoices/eval-output`
(git-ignored).

To delete a saved invoice, use Data Explorer in the portal (Cosmos → Data Explorer → `workbench` →
`invoices` → Items → select → Delete); the app has no delete endpoint.

## Agent Service (Developer Assistant)
The deploy adds a Foundry **project** (`workbench`) on the existing Foundry resource and the role **Foundry User**
(previously named Azure AI User) for you and for the project's managed identity. `bootstrap.ps1` writes
`GenerativeAi:ProjectEndpoint` to user-secrets.

`bootstrap.ps1 -Seed agent` creates the agent `developer-assistant` from
`setup/Workbench.Setup/developer-assistant-agent.json` (instructions and tool descriptions). Run it again after
changing the file. The tool names must match `DeveloperTools.Run` in the API.

To measure whether the agent chooses the right tools, run the evaluation. It asks the real agent the questions in
`setup/Workbench.AgentEval/questions.json`, compares with the expected tools, and lets Foundry's Tool Selection
evaluator judge the same answers. It takes one to two minutes and prints a link to the run in the Foundry portal. No new
resource or role is needed; the judge is the existing `gpt-5-mini` deployment.

```powershell
dotnet run --project setup/Workbench.AgentEval -- assistant
```

## Agentic Workflow (travel planner)
No new Azure resource or role: the agents use the existing `gpt-5-mini` deployment. The weather comes from
OpenWeather, which needs an API key of your own. It is the only key in the app (ADR 042) and is kept in
user-secrets, never in the repo. The command asks for the key without showing it (PowerShell 7):

```powershell
dotnet user-secrets set "OpenWeather:ApiKey" (Read-Host -MaskInput "OpenWeather key") --project src/Workbench.Api | Out-Null
```

Without the key the plan says that there is no forecast. A new key can take a while to become active (401 in the log).

To measure whether each travel agent follows its instructions, run the evaluation. It runs the five agents on the trips in
`setup/Workbench.AgentEval/trips.json` and uses a few exact rules and Foundry's Task Adherence evaluator (preview). It
takes about four minutes.

```powershell
dotnet run --project setup/Workbench.AgentEval -- travel
```

## Speech slice (Slice 6)
No new resource or role: Azure Speech fast transcription runs on the existing Foundry resource
(custom subdomain, Entra token, **Cognitive Services User**). `Speech:Endpoint` and
`Speech:Locale` are optional; they fall back to `Rag:FoundryEndpoint` and `en-US`.
The prepared call is `samples/speech/stt-sample - warranty.wav` and the prepared SSML story is `samples/speech/story.ssml.xml`; both ship with the API as `Assets/speech`. Text-to-speech uses the same endpoint (`/tts/cognitiveservices/v1`).

## Image Studio slice (Slice 7)
One new model deployment on the existing Foundry resource: `gpt-image-2` (GlobalStandard, capacity 2, the whole
quota in swedencentral). No new resource or role. Re-run `bootstrap.ps1` (use `-Seed none`); it writes
`Images:Deployment` to user-secrets (`Images:Endpoint` falls back to `Rag:FoundryEndpoint`). The prepared
photo is `samples/image studio/deffy.jpg`. A call takes 30–50 s and the rate limit is tight; a 429 means
wait the number of seconds it says.

## AI Language slice (Slice 8)
No new resource, role or deployment: Azure Translator runs on the existing Foundry resource (custom
subdomain, Entra token, **Cognitive Services User**). `Language:Endpoint` is optional and falls back to
`Rag:FoundryEndpoint`. The Arabic input and the Swedish PII text (fictional data only) are fixed in the
API (`LanguageSamples`). PII detection uses the Azure AI Language `analyze-text` API on the same resource.

## Run the bootstrap
```powershell
.\setup\bootstrap.ps1
```
Without `-SubscriptionId` the script uses the subscription `az` is currently set to
(`az account show`). Optional overrides: `-SubscriptionId`, `-ResourceGroup`, `-Location`, `-PrincipalId`.

Choose what to seed with `-Seed` (`none` is the default; `all` runs all four):
```powershell
.\setup\bootstrap.ps1 -Seed rag       # BMW PDFs only
.\setup\bootstrap.ps1 -Seed reviews   # AI Search Lab reviews only
.\setup\bootstrap.ps1 -Seed reviews -Rebuild   # drop and recreate first (after changing fields)
.\setup\bootstrap.ps1 -Seed analyzer  # Content Understanding image analyzer only
.\setup\bootstrap.ps1 -Seed agent     # Developer Assistant agent only
.\setup\bootstrap.ps1 -Seed none      # deploy infrastructure, roles and secrets only
```

The script ensures the resource group, deploys the Bicep (monitoring, the RAG slice and Cosmos), stores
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

Starting the API from **Visual Studio** uses the `launchSettings.json` profiles, which set
`AZURE_TOKEN_CREDENTIALS=AzureCliCredential` so the API uses your `az login` identity instead of
the account VS is signed in with (a wrong account gives 401 from Document Intelligence). Keep
`az login` fresh.

## Verify
- `GET /health` → `200` — liveness.
- `GET /ready` → `200` with `credentialReady: true` — proves the Entra credential
  can acquire a token. Locally this uses your `az login` identity.
