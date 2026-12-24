# Microsoft ai engineer — Project Plan

Status: **Baseline locked, build complete (2026-12-24)**. Change scope only after explicit approval from Jamal.

## Purpose

A developer-focused, demo-reliable Azure AI learning workbench for AI-103 and internal CODE demonstrations. Not a business product and not an AI-200 lab.

## Stack and boundaries

- Client: React, TypeScript, Vite, Bootstrap 5 (utility classes).
- API: ASP.NET Core 10 with FastEndpoints, C#, feature-oriented vertical slices.
- Azure access: `DefaultAzureCredential` and Microsoft Entra/RBAC. No API keys, secrets or connection strings for Azure authentication.
- Infrastructure: Bicep for Azure resources, identities, role assignments and relevant model deployments.
- Setup/seed: code for data-plane configuration, indexes, analyzers and sample data.
- Runtime: .NET API consumes prepared resources; React calls only the API.
- Monitoring: ILogger/Application Insights, without a custom monitoring dashboard.

## Eight pages, in navigation order (AI Search first; `/search` is the start page)

### 1. AI Search Lab

- 2,000 clearly labeled **fictional** tourist reviews from ten European cities (Barcelona, Rome, Paris, Lisbon, Amsterdam, Berlin, Prague, Vienna, Athens, Stockholm) in eleven categories: hotels, restaurants (with cuisine, including halal), bars, clubs, tours & activities, shopping malls, locals & hospitality, car rental, internet & connectivity, public transport and city prices. Written with Claude agents in a separate generator outside this repo; no third-party review data.
- Seed the dataset into a separate Azure AI Search index before the demo; the indexer adds a sentiment label (V3 Sentiment skill) and embeddings (integrated vectorization).
- UI: query; city, category, restaurant cuisine, sentiment and rating filters; **retrieval** selection `Text (BM25) | Vector | Hybrid`; **semantic reranking** (a switch, off by default, working in Text, Vector and Hybrid; for Vector the query text is passed as the semantic query).
- A visual `Search Pipeline` illustrates the selected retrieval/reranking steps; it is explanatory UI, not an Azure feature.
- Display returned review cards and relevant available scores. Semantic ranker reranks candidates; it is not an independent corpus retrieval mode. Validate supported combinations, candidate limits and score meanings before implementation.
- Endpoint: `POST /api/search/reviews`.

### 2. RAG Chat

- Source: the two **BMW Group reports** (2022 + ESG 2024) under `samples/rag-docs`, uploaded to Azure Blob Storage and indexed **before** the demo through setup code, not React.
- Model host: **Azure AI Foundry** — `text-embedding-3-small` (embeddings) + `gpt-5-mini` (chat).
- Indexing: **Azure AI Search integrated vectorization** — the **Document Layout skill** (text mode) cracks the PDFs into layout-aware text and chunks them (fixed size, with page metadata), `AzureOpenAIEmbedding` embeds each chunk, and index projections write one document per chunk with source file + page; a query-time vectorizer embeds the question.
- Retrieval: **hybrid (BM25 + vector) + semantic reranking** (`semanticSearch 'free'`).
- React chat sends a question to .NET; backend queries Azure AI Search (hybrid + semantic), grounds a Foundry chat response and returns answer plus citations (file + page).
- **No UI PDF upload or runtime indexing.**
- Endpoint: `POST /api/rag/chat`.

### 3. Agent Service (Developer Assistant)

- An agent in Foundry Agent Service (ADR 040) for a simulated development team, with conversation memory and tool calling: the model requests tools, .NET runs them, the results go back to the model, and the model writes the answer.
- Tools: `GetBuildStatus`, `GetRecentDeployments`, `GetOpenIncidents`. Fixed synthetic in-memory data, read-only, clearly labeled as demo data. No customer-support or warranty scenario.
- UI: **Chat** and **Tool Execution Log** (what the model requested, what .NET ran, arguments, result, order).
- Demo point: a successful build does not mean production is healthy. The assistant does not make the deployment decision.
- Endpoints: `POST /api/generative-ai/developer-assistant` (ask) and `GET` on the same path (agent name and version).

### 4. Agentic Workflow (travel planner)

- Several agents plan a trip in a Microsoft Agent Framework workflow (ADR 041). The graph decides the order, not the model.
- **Sequential:** Place → Weather → Planner. **Parallel:** Place → approval → (Sights, Weather, Food) → Planner.
- **Human approval (parallel only):** the workflow waits until the user approves the suggested city or writes another one (at most five minutes). No other agent starts before that.
- The Weather agent has one .NET tool, `GetForecast` (OpenWeather, five days ahead, API key in user-secrets, ADR 042). Sights and food come from the model's own knowledge. If there is no forecast, the plan says so.
- UI: the graph, with each agent's status, time and answer as it works, and the finished plan. Nothing is stored.
- Endpoints: `POST /api/agent-workflow/travel-plan` (server-sent events) and `POST /api/agent-workflow/travel-plan/{runId}/approval`.

### 5. Content (two modes via switcher)

**Content Understanding**

- **Image analysis:** a prepared photo of work at an open meter cabinet -> custom image analyzer (own field schema) -> visible facts and possible hazards, with missing insulating gloves first. Endpoint: `POST /api/content/image-safety`.
- No general document management or persistence.

**Document Intelligence: advanced Swedish invoices**

- User uploads a Swedish invoice PDF/image for analysis; begin with `prebuilt-invoice`, measure Swedish field coverage, especially OCR and Bankgiro/Plusgiro; consider custom extraction only if evidence shows a gap.
- Map extraction to a typed C# invoice object: supplier, organization number, invoice number/dates, payment account type and number, OCR, amounts, currency, VAT summary, complete line items, quantities, unit prices, tax rates and totals, where available.
- Validate/normalize extracted fields. Logical invoice identity derives deterministically from normalized **Bankgiro or Plusgiro + OCR**. Same identity must not create a duplicate. If either identity field is absent/ambiguous, do not invent an ID: return a validation/review outcome.
- Persist **only structured invoice content** to Cosmos DB for NoSQL. Uploaded PDF/image is transient and is not stored in Cosmos, Blob, Base64 or other persistent storage.
- UI: upload/analyze/save; invoices table; click row -> detail modal showing all invoice information and lines.
- Endpoints: `POST /api/invoices/analyze`, `POST /api/invoices`, `GET /api/invoices`, `GET /api/invoices/{id}`.
- Cosmos partition key is `/id`, and documents are created, never upserted, so Cosmos refuses a duplicate (ADR 033).

### 6. AI Language

- Prepared Arabic input: `السويد بلد جميل` ("Sweden is a beautiful country").
- Translate meaning into Swedish (service result: Sverige är ett vackert land).
- Transliterate Arabic script into Latin characters (service result: al-swid balad jamil).
- Show actual service responses, not hardcoded expected strings.
- PII detection on a prepared Swedish text with fictional personal data: category and confidence, plus the redacted text (ADR 037).
- Endpoints: `POST /api/language/translate`, `POST /api/language/transliterate`, `POST /api/language/pii`.

### 7. Speech (STT/TTS switcher)

**Speech-to-Text**

- Prepared audio: "My customer id is 4341, my HP Astra 200 computer battery is not charging at all and I would like to change it. I still have warranty."
- STT -> transcript (with confidence). Audio in, text out: no language model, no extraction and no tool call.
- Endpoint: `POST /api/speech/transcribe`.

**Text-to-Speech**

- Show a **read-only SSML XML box** in React. A female narrator tells a story and performs dialogue between a young girl and her father. Two voices play the parts (Jane narrates and plays the girl, Davis is the father) using `mstts:express-as` **styles** that the voices/list API reports for each voice.
- No English voice supports `role` (only four zh-CN voices do), so `role` is not used (ADR 018, revised). Verify styles against the voice list; do not assume support from XML syntax alone, because unsupported attributes are ignored silently.
- Generate playable audio. Endpoint: `POST /api/speech/synthesize`.

### 8. Image Studio

- Prepared car image.
- One button: change surrounding environment while preserving the car as well as possible.
- Endpoint: `POST /api/images/change-environment` (streams previews).
- Validate selected image model/endpoint supports requested editing with Entra-based access.

## Repository layout

```text
Microsoft-ai-engineer/
├── README.md
├── .claude/                        # project-plan.md, ARCHITECTURE_DECISIONS.md, CLAUDE.md, CURRENT_STATE.md
├── src/
│   ├── Workbench.Api/              # endpoints, feature orchestration
│   ├── Workbench.Client/           # eight pages and UI components
│   ├── Workbench.Contracts/        # C# API contracts
│   └── Workbench.Infrastructure/   # Azure SDK integrations
├── infra/
│   ├── main.bicep
│   ├── modules/                    # storage, search, cosmos, foundry, monitoring, RBAC
│   └── parameters/                 # environment-specific nonsecret settings
├── setup/                          # bootstrap.ps1, seed code (Workbench.Setup), invoice measurement (Workbench.InvoiceEval)
├── samples/
│   ├── rag-docs/                   # RAG source PDFs (BMW Group reports)
│   ├── ai-search-synthetic/        # fictional tourist reviews + schema (Slice 4)
│   ├── invoices/                   # fictional Swedish invoices + expected values
│   ├── content understanding/      # photo for the image analysis
│   ├── speech/                     # call recording and SSML story
│   └── image studio/               # car photo
└── docs/                           # setup guide, study notes, lab plan, Postman collection
```

## Bootstrap contract

**Bicep provisions -> setup configures/seeds -> runtime consumes.**

1. Authenticate to chosen Azure tenant/subscription and select target subscription.
2. Bootstrap script deploys Bicep at the correct scope, including resource group if needed.
3. Bicep creates resource infrastructure, appropriate identities, RBAC, Cosmos database/container, monitoring and required model deployments where supported.
4. Bootstrap obtains nonsecret deployment outputs and runs idempotent setup code: RAG PDF to Blob, index/chunks/embeddings, review index and seed (sentiment + embeddings), analyzers if needed.
5. Verify service access and readiness before demo.
6. Re-running bootstrap should converge without duplicate data or destructive changes.

Portability is **conditional** on adequate Azure permissions, regional service/model availability, quotas, and role-assignment propagation. Cosmos data-plane permissions may require a service-specific RBAC configuration. Any service lacking the required Entra auth path must be identified before implementation, not silently changed to keys.

## API architecture

Feature-oriented vertical slices: `Rag`, `GenerativeAi`, `Travel`, `AiSearch`, `ContentUnderstanding`, `Invoices`, `Speech`, `Images`, `Language`. Endpoints and feature orchestration stay close to each use case. Azure integrations belong in Infrastructure. Only introduce interfaces where a real boundary needs them (e.g. invoice analyzer/store). Avoid generic repositories, MediatR/CQRS, speculative factories and unnecessary Application layers.

## Implementation sequence

1. **Foundation:** solution, project references, React shell with six routes, local API connectivity and `GET /health`. No Azure code yet.
2. **Infrastructure/bootstrap:** Bicep, RBAC, shared `DefaultAzureCredential`, setup skeleton; verify deployment and identity access.
3. **RAG:** BMW report set seeded/indexed via AI Search integrated vectorization (Azure AI Foundry models), hybrid + semantic retrieval API, React chat + citations, end-to-end Azure test.
4. **AI Search:** synthetic data, index/seed, text/vector/hybrid and semantic reranking UI, filters, comparison.
5. **Content / Invoice:** first validate `prebuilt-invoice` against Swedish samples, then mapping, identity, Cosmos, table/modal. Image analysis is a small independent sub-slice.
6. **Speech:** STT, then SSML/TTS.
7. **Image Studio:** environment edit.
8. **AI Language:** translate/transliterate and PII detection.
9. **Polish:** consistent loading/errors, logging/diagnostics, documentation, demo rehearsal.

The eight-page scope is fixed; implementation may be split into smaller tasks without adding pages.

## Done means

A slice works against real Azure services with the intended identity/RBAC, relevant builds/tests pass, expected UI works, and Jamal can explain the request/data flow. No mocks/TODOs presented as completion.

## Out of scope

No AI-200-specific expansion (AKS, KEDA, Service Bus, Redis, PostgreSQL, Functions solely for exam coverage); no user accounts, generic admin portal, CI/CD project, or original invoice file persistence.
