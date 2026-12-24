# AI-103 Workbench

A developer-focused, demo-reliable **Azure AI learning workbench** built while studying for
the **Microsoft AI-103** certification. It walks through the core Azure AI services —
Azure AI Foundry, Azure AI Search, Document Intelligence, Speech, Vision and Language —
as a set of small, self-contained demos behind a single React app and a .NET API.

> This is a learning/demo project, not a product. Every slice is designed to be explainable
> end-to-end and to run against **real Azure services** using Microsoft Entra identity only.

## The eight pages

| #   | Page              | What it demonstrates                                                                                                                               | Status  |
| --- | ----------------- | -------------------------------------------------------------------------------------------------------------------------------------------------- | ------- |
| 1   | **AI Search**     | Text / Vector / Hybrid retrieval + semantic reranking over fictional European tourist reviews, with sentiment + filters                            | ✅ Done |
| 2   | **RAG**           | Grounded Q&A over a pre-indexed document set (BMW Group reports) with citations                                                                    | ✅ Done |
| 3   | **Agent Service** | Developer Assistant: a full tool-calling cycle over synthetic build, deployment and incident data, with a tool execution log                       | ✅ Done |
| 4   | **Agentic Workflow** | Five agents plan a trip in a Microsoft Agent Framework workflow, sequentially or in parallel, with a real weather forecast (OpenWeather) | ✅ Done |
| 5   | **Content**       | Advanced Swedish invoice analysis (Document Intelligence → validation → Cosmos DB) + image analysis with a custom analyzer (Content Understanding) | ✅ Done |
| 6   | **AI Language**   | Translate and transliterate prepared Arabic text (Azure Translator), with the raw service response; PII detection on a Swedish text                | ✅ Done |
| 7   | **Speech**        | Speech-to-text (audio in, transcript out); SSML text-to-speech with two voices and styles                                                          | ✅ Done |
| 8   | **Image Studio**  | Change a car's environment, with streamed previews (gpt-image-2)                                                                   | ✅ Done |

## Architecture

```
React (Vite)  ──HTTP──►  ASP.NET Core API (FastEndpoints)  ──SDK──►  Azure AI services
   UI only                  feature-oriented vertical slices            via Entra identity
```

- **Provisioning model:** `Bicep provisions → setup configures/seeds → runtime consumes.`
- **Auth:** every Azure client uses `DefaultAzureCredential` (Entra ID). **No API keys,
  connection strings or secrets** — data-plane access is granted via RBAC.
  The one exception outside Azure is OpenWeather, which has no Entra sign-in: its key is kept in user-secrets.
- **Locally:** your `az login` identity. **When hosted:** a managed identity with scoped roles.

### RAG slice

The BMW reports are stored in Blob and indexed **before** the demo via **Azure AI Search
integrated vectorization**: an indexer reads each PDF, **Azure AI Document Intelligence**
cracks it into layout-aware text and chunks it into fixed-size, page-tagged pieces, each piece
is embedded, and one index document is written per chunk (with its source file and page). At runtime the API runs a
**hybrid (BM25 + vector) + semantic** query — the query text is embedded by the search
service's own _vectorizer_ — then grounds an **Azure AI Foundry** chat response and returns
the answer with source/page citations. No upload or indexing happens in the UI.

## How the RAG slice works

A worked example of **Retrieval-Augmented Generation (RAG)** on Azure. If you're new to Azure
AI Search, here's what each moving part does.

### Seed time (once, before the demo) — `setup/Workbench.Setup`

Run by `bootstrap.ps1 -Seed rag` (or `-Seed all`) after the infrastructure is deployed. It turns PDFs into searchable,
vectorized chunks:

1. **Upload** the BMW PDFs to Blob Storage.
2. **Data source** — tells Azure AI Search where the PDFs live (connected with the search
   service's managed identity — no keys).
3. **Index** (`rag-index`) — the _shape_ of the searchable data. Each row is one **chunk** and
   holds `chunk` (the text, for keyword search), `text_vector` (its embedding, for vector
   search), plus `title` and `page` for citations.
4. **Skillset** — the _processing pipeline_ applied to each PDF:
   - **Document Intelligence Layout skill** (text mode) cracks the PDF into layout-aware text and
     chunks it into fixed-size pieces (`chunkingProperties`: 8000 characters, 1000 overlap), each
     tagged with its page via `locationMetadata`.
   - **Azure OpenAI embedding skill** turns each chunk's text into a vector.
   - **Index projections** write one index row per chunk (the "fan-out").
5. **Indexer** ties data source → skillset → index together and runs the whole pipeline.

> **Chunk vs. page:** a chunk is a _fixed-size slice of text_ (~8000 chars, with overlap), not a
> page. A chunk can cross a page boundary, so the stored `page` is _where the chunk is located_
> (its start page) — used as a best-effort citation.

### Query time (per question) — the API

1. The question is sent to Azure AI Search, whose **vectorizer** embeds it with the same model
   used at seed time (so document and query vectors are comparable).
2. A **hybrid** search runs — BM25 keyword matching on `chunk` **plus** vector similarity on
   `text_vector` — fused, then re-ordered by the **semantic** ranker.
3. The top chunks (with `title` and `page`) go into a grounded prompt for the **Azure AI
   Foundry** chat model, which answers _only_ from that context and cites its sources.
4. Each citation shown in the UI uses the semantic ranker's **extractive caption** — the most
   relevant passage of the chunk — so you see the sentence that supports the answer rather than
   the chunk's opening page-header text.

The UI is a chat-style page (`RagChatPage.tsx`): a conversation thread with a collapsible
**Sources** list per answer. Each question is answered independently — there is no multi-turn
memory in this slice.

### Two models, two jobs

- **`text-embedding-3-small`** — turns text into vectors (documents at seed time, the question at
  query time).
- **`gpt-5-mini`** — writes the final grounded answer from the retrieved chunks.

### Agent Service slice

**Developer Assistant.** An agent in **Foundry Agent Service**. Foundry stores its instructions, its three function
definitions and the conversation, so the API sends only the new question and a conversation id. The agent requests
the tools it needs; .NET runs them and sends each result back with its call id; the agent then answers or asks for
more (at most 5 rounds). The page shows the chat and a log of what the model **requested** and what .NET **ran**.
Foundry deletes conversations after 60 days. All data is synthetic and every tool is read-only.

### Agentic Workflow slice

**Travel planner.** Several agents plan a trip in a **Microsoft Agent Framework** workflow, which runs in the API. The
graph decides the order, not the model: **sequentially** (Place → Weather → Planner) or **in parallel** (Place → your approval → Sights,
Weather and Food at the same time → Planner). The parallel workflow waits until you approve the city or write another one. The weather agent has one .NET tool that gets a real five-day forecast
from OpenWeather; if there is no forecast, the plan says so. Each step is streamed to the page as server-sent events,
so the graph shows every agent as it works.

### Content slice

**Invoices.** You upload a Swedish invoice (PDF/PNG/JPG). The API sends it, in memory only, to
**Document Intelligence** (`prebuilt-invoice`, key-value pairs on), maps the result to a typed
invoice, derives the VAT summary from the lines and validates it. Bankgiro/Plusgiro + OCR give the
invoice a deterministic id (`BG-50501055_2025041779`); if the account or OCR is missing, ambiguous
or fails its checksum, or the arithmetic does not add up, the outcome is **Needs review**. Only **approved** invoices can be saved, and saving
writes **only the structured invoice** to **Cosmos DB** (serverless, Entra-only); the same account +
OCR cannot be saved twice (HTTP 409). The UI has the analyze/review/save card, a table of saved
invoices and a detail modal.

**Image analysis.** A prepared photo of a person working at an open meter cabinet is sent to a **custom
Content Understanding analyzer** with our own field schema. The page shows the possible hazards as a
warning, starting with the missing insulating gloves, and separately what is visible in the image. It is
not a safety or compliance verdict.

### AI Language slice

A fixed Arabic text (`السويد بلد جميل`) goes to **Azure Translator** twice: _translate_ gives the meaning in
Swedish (`Sverige är ett vackert land`), _transliterate_ gives the same words in Latin letters (`al-swid balad jamil`).
The UI shows each result next to the service's raw JSON, so the demo is real service output, not
strings written in advance. A Swedish text with only fictional personal data is run through **PII detection**
(Azure AI Language): a table lists what was found with its category (for example the Swedish
`SENationalID` for a personnummer) and confidence, next to the redacted text from the service. Translator and Language run
on the Foundry resource: no new resource or role.

### Speech slice

**Speech to text.** A prepared recording (`samples/speech`) is transcribed with **Azure Speech fast
transcription**. The UI plays the recording and shows the transcript with its confidence; no language
model is involved.

**Text to speech.** A prepared SSML file is shown with syntax colouring and spoken with Azure Speech on
click. Two voices play the story (Jane narrates and plays the girl, Davis is the father) with
`mstts:express-as` styles. No English voice supports `role`, so styles and voices do the casting.

### Image Studio slice

A prepared car photo is edited by a **gpt-image-2** deployment on Azure AI Foundry
(`images/edits`, Entra token). One button swaps the surroundings (a fixed prompt, so the demo is predictable). A call takes about half a
minute. While the surroundings are being changed, the page shows previews as they arrive (server-sent events).

## Tech stack

- **Client:** React + TypeScript + Vite + Bootstrap 5 (utility classes)
- **API:** ASP.NET Core (net10.0) with FastEndpoints
- **Azure:** AI Foundry (also hosts Document Intelligence, Content Understanding, Speech, Translator and the image model), AI Search, Blob Storage, Cosmos DB, Application Insights
- **Infrastructure:** Bicep (resources, model deployments, identities, RBAC)

## Repository layout

```text
.claude/        # locked baseline: project plan, architecture decisions, current state
infra/          # Bicep: main.bicep + modules (monitoring, storage, foundry, search, cosmos, rbac)
setup/          # idempotent bootstrap + data-plane seed tooling + invoice field-coverage evaluation
samples/        # source data: rag-docs (BMW PDFs), ai-search-synthetic (reviews), invoices, content understanding (image analysis photo), speech (call audio + SSML), image studio (car photo)
docs/           # setup guide (setup.md), agent lab plan in Swedish (lab-plan.md), study notes on indexing (indexing-anatomy.md), agents (agents-anatomy.md) and the parallel travel workflow (travelworkflow-parallel.md), Postman collection
src/
  Workbench.Api/            # endpoints, feature orchestration
  Workbench.Client/         # the eight pages and UI (src/models, src/helpers, src/pages)
  Workbench.Contracts/      # shared API contracts
  Workbench.Infrastructure/ # Azure SDK integration (shared credential, clients)
```

## Status

The build is complete (2026-12-24): all eight pages work against real Azure. There are no automated tests.

- ✅ **Foundation** — solution, four projects, React shell with six routes, `/health` + `/ready`.
- ✅ **Infrastructure (minimal)** — Log Analytics + Application Insights, deployed and verified
  against real Azure (`/ready` returns `credentialReady: true`).
- ✅ **RAG** — end-to-end and verified against real Azure. Infrastructure (Storage, AI Foundry,
  AI Search + RBAC) deployed; the seed/indexing pipeline (`setup/Workbench.Setup`) builds the
  AI Search integrated-vectorization objects via `bootstrap.ps1`; the runtime API
  (`POST /api/rag/chat`, hybrid + semantic retrieval) returns grounded answers with page-level
  citations, shown in a chat-style React UI.
- ✅ **Agent Service** — `POST /api/generative-ai/developer-assistant`: an agent in Foundry Agent Service with
  conversation memory and three .NET tools over synthetic data. Verified against real Azure.
- ✅ **Agentic Workflow** — `POST /api/agent-workflow/travel-plan`: five agents in a Microsoft Agent Framework workflow,
  sequential or parallel, streamed step by step, with human approval of the city in the parallel one. Verified against real Azure and OpenWeather. Needs an OpenWeather key
  in user-secrets (see [`docs/setup.md`](docs/setup.md)).
- ✅ **AI Search** — 2,000 fictional tourist reviews from ten European cities, indexed with
  **Azure sentiment** + vectors (JSON-array indexer + V3 Sentiment skill + integrated
  vectorization). `POST /api/search/reviews` runs the query as **Text / Vector / Hybrid**
  (optional semantic reranking, switchable, on all three modes), with city / category / cuisine / sentiment / rating
  filters and a filter-only browse. The UI has example questions in English and Swedish against English
  reviews (so BM25 and semantic ranking can be compared) and a Search Pipeline visualization. The whole app is in **dark mode**.

- ✅ **Content** — `POST /api/invoices/analyze` (Document Intelligence → typed invoice, VAT summary,
  Ok / Needs review), `POST/GET /api/invoices` (Cosmos DB, duplicate → 409) with a table and detail
  modal, and `POST /api/content/image-safety` (custom Content Understanding image analyzer). Verified against real Azure.
- ✅ **Speech** — `POST /api/speech/transcribe` (fast transcription → transcript) and `GET /api/speech/ssml` + `POST /api/speech/synthesize` (SSML →
  MP3), with a switcher UI. Verified against real Azure; no extra Azure resource or role needed.
- ✅ **Image Studio** — `POST /api/images/change-environment`
  (gpt-image-2 edit, fixed prompt, streamed previews) with a before/after UI. Verified against real Azure;
  needs the `gpt-image-2` deployment from `bootstrap.ps1`.
- ✅ **AI Language** — `GET /api/language/sample`, `POST /api/language/translate` and
  `POST /api/language/transliterate` (Azure Translator, Arabic → Swedish / Latin) and `POST /api/language/pii`
  (PII detection on a Swedish text); the translate/transliterate cards show the raw service JSON. Verified against real Azure; no extra Azure resource or role needed.

See [`.claude/CURRENT_STATE.md`](.claude/CURRENT_STATE.md) for the detailed, up-to-date state.

## Postman

`docs/Ai Workbench.postman_collection.json` has a request for every endpoint, grouped by feature. Import it
in Postman and set the collection variable `baseUrl` (default `http://localhost:5240`, the API's HTTP
launch profile). The invoice upload request has no file attached: pick
`samples/invoices/inv-01-bankgiro.pdf` from this repo in the `file` field before sending.

## Getting started

### Prerequisites

- .NET SDK (targets `net10.0`)
- Node.js (for the React client)
- Azure CLI, signed in (`az login`) with rights to the target subscription
- An Azure subscription with quota for the chosen models in the target region

### Provision Azure infrastructure

```powershell
./setup/bootstrap.ps1 -Seed all
```

This resolves your principal, deploys the Bicep, stores nonsecret endpoints in the API's
user-secrets, and creates the search indexes, the image analyzer and the Developer Assistant agent. Re-running converges without duplicate data or destructive changes.

> The deploy also creates the Cosmos DB account and the Cosmos SQL role assignment. Without
> `-Seed` the script deploys infrastructure and secrets only, and seeds nothing.

> Deploying the role assignments requires **Owner** or **User Access Administrator** on the
> resource group.

### Run locally (two processes)

```powershell
dotnet run --project "src/Workbench.Api/Workbench.Api.csproj" --launch-profile https
```

```powershell
npm --prefix "src/Workbench.Client" run dev
```

If you start the API from Visual Studio, `launchSettings.json` makes it use your `az login`
identity (`AZURE_TOKEN_CREDENTIALS=AzureCliCredential`) so VS's own sign-in is not picked up by
mistake. The Vite dev server proxies `/health` and `/api` to the API. See [`docs/setup.md`](docs/setup.md)
for full details.

## License

Personal learning project — not affiliated with or endorsed by BMW or Microsoft. Sample
documents are public reports used solely for demonstration.
