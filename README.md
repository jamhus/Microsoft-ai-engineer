# AI-103 Workbench

A developer-focused, demo-reliable **Azure AI learning workbench** built while studying for
the **Microsoft AI-103** certification. It walks through the core Azure AI services —
Azure AI Foundry, Azure AI Search, Document Intelligence, Speech, Vision and Language —
as a set of small, self-contained demos behind a single React app and a .NET API.

> This is a learning/demo project, not a product. Every slice is designed to be explainable
> end-to-end and to run against **real Azure services** using Microsoft Entra identity only.

## The six pages

| # | Page | What it demonstrates | Status |
|---|------|----------------------|--------|
| 1 | **RAG** | Grounded Q&A over a pre-indexed document set (BMW Group reports) with citations | 🚧 In progress |
| 2 | **AI Search** | Text / Vector / Hybrid retrieval + semantic reranking over synthetic reviews | ⬜ Planned |
| 3 | **Content** | Handwriting extraction + advanced Swedish invoice analysis (Document Intelligence → Cosmos) | ⬜ Planned |
| 4 | **Speech** | Speech-to-text + structured extraction + local tool call; SSML role-based text-to-speech | ⬜ Planned |
| 5 | **Image Studio** | Change a car's environment; remove background to a transparent PNG | ⬜ Planned |
| 6 | **AI Language** | Translate and transliterate prepared Arabic text | ⬜ Planned |

## Architecture

```
React (Vite)  ──HTTP──►  ASP.NET Core API (FastEndpoints)  ──SDK──►  Azure AI services
   UI only                  feature-oriented vertical slices            via Entra identity
```

- **Provisioning model:** `Bicep provisions → setup configures/seeds → runtime consumes.`
- **Auth:** every Azure client uses `DefaultAzureCredential` (Entra ID). **No API keys,
  connection strings or secrets** — data-plane access is granted via RBAC.
- **Locally:** your `az login` identity. **When hosted:** a managed identity with scoped roles.

### RAG slice (current)

The BMW reports are stored in Blob and indexed **before** the demo via **Azure AI Search
integrated vectorization** (indexer cracks the PDFs → `SplitSkill` chunks →
`AzureOpenAIEmbedding` embeds → index projections write one document per chunk). At runtime
the API runs a **hybrid (BM25 + vector) + semantic** query — the query is embedded by the
search service's vectorizer — then grounds an **Azure AI Foundry** chat response and returns
the answer with source/page citations. No upload or indexing happens in the UI.

## Tech stack

- **Client:** React + TypeScript + Vite + Bootstrap 5 (utility classes)
- **API:** ASP.NET Core (net10.0) with FastEndpoints
- **Azure:** AI Foundry, AI Search, Blob Storage, Cosmos DB, Application Insights
- **Infrastructure:** Bicep (resources, model deployments, identities, RBAC)

## Repository layout

```text
.claude/        # locked baseline: project plan, architecture decisions, current state
infra/          # Bicep: main.bicep + modules (monitoring, storage, foundry, search, rbac)
setup/          # idempotent bootstrap + data-plane seed tooling
docs/           # setup guide + RAG source documents (docs/rag-docs)
src/
  Workbench.Api/            # endpoints, feature orchestration
  Workbench.Client/         # the six pages and UI
  Workbench.Contracts/      # shared API contracts
  Workbench.Infrastructure/ # Azure SDK integration (shared credential, clients)
```

## Status

- ✅ **Foundation** — solution, four projects, React shell with six routes, `/health` + `/ready`.
- ✅ **Infrastructure (minimal)** — Log Analytics + Application Insights, deployed and verified
  against real Azure (`/ready` returns `credentialReady: true`).
- 🚧 **RAG** — infrastructure (Bicep) authored; seed, API and UI in progress.

See [`.claude/CURRENT_STATE.md`](.claude/CURRENT_STATE.md) for the detailed, up-to-date state.

## Getting started

### Prerequisites

- .NET SDK (targets `net10.0`)
- Node.js (for the React client)
- Azure CLI, signed in (`az login`) with rights to the target subscription
- An Azure subscription with quota for the chosen models in the target region

### Provision Azure infrastructure

```powershell
./setup/bootstrap.ps1
```

This resolves your principal, deploys the Bicep, and stores nonsecret endpoints in the API's
user-secrets. Re-running converges without duplicate data or destructive changes.

> Deploying the role assignments requires **Owner** or **User Access Administrator** on the
> resource group.

### Run locally (two processes)

```powershell
dotnet run --project "src/Workbench.Api/Workbench.Api.csproj" --launch-profile https
```

```powershell
npm --prefix "src/Workbench.Client" run dev
```

The Vite dev server proxies `/health` and `/api` to the API. See [`docs/setup.md`](docs/setup.md)
for full details.

## License

Personal learning project — not affiliated with or endorsed by BMW or Microsoft. Sample
documents are public reports used solely for demonstration.
