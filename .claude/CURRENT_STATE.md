# Current State — AI-103 Workbench

> Resume pointer for a fresh session. Read the baseline first (`project-plan.md`,
> `ARCHITECTURE_DECISIONS.md`, `CLAUDE.md`), then this file for where we actually are.
> **Keep this file updated at the end of each slice.**

_Last updated: 2026-12-24 (the build is complete: all eight pages and the three agent labs)_

## Where we are

- **Slice 1 — Foundation (step 1): COMPLETE & verified.** Committed + pushed
  (`a2e001f`, `4bd9479`).
- **Slice 2 — Infrastructure, minimal (step 2): COMPLETE, verified against real
  Azure & committed** (`f5ad0ff`, `e44c933`). `/ready` returns `credentialReady: true`.
- **Slice 3 — RAG: COMPLETE & verified against real Azure.** All four bites (Bicep infra,
  seed/indexing, runtime API, chat UI) done end-to-end: grounded answers with page-level
  citations, shown in a chat-style React UI. See "Slice 3 — RAG (complete)" below.
- **Slice 4 — AI Search: COMPLETE.** Seeded to real Azure and accepted by Jamal. 2,000 fictional
  European tourist reviews; Text / Vector / Hybrid retrieval, semantic reranking, filters,
  pipeline viz.
- **Slice 5 — Content: COMPLETE.** Advanced Swedish invoices (Document Intelligence
  `prebuilt-invoice` → mapping/validation → Cosmos DB, table + detail modal). 5a–5d verified against real Azure; the UI has been used
  by Jamal. See "Slice 5 — Content (complete)" below.
- **Slice 6 — Speech: COMPLETE.** 6a (STT → transcript; the warranty tool call was removed 2026-12-22), 6b (SSML/TTS)
  and the UI for both are done and verified against real Azure. See "Slice 6" below.
- **Slice 7 — Image Studio: COMPLETE.** Environment change with streamed previews (background removal was removed 2026-12-23) with
  a `gpt-image-2` deployment; verified against real Azure. See "Slice 7" below.
- **Slice 8 — AI Language: COMPLETE.** Azure Translator translate + transliterate on prepared Arabic text, plus
  PII detection on a prepared Swedish text; verified against real Azure. See "Slice 8" below.
- **CODE demo brief (2026-12-22):** STT reduced to a transcript (done), Developer Assistant (done, see
  "Agent Service" below). Image analysis (done, see 5e).

- **After the demo:** agent labs, planned in `docs/lab-plan.md` (all three labs done): Developer Assistant on Foundry
  Agent Service, and the travel planner as a MAF workflow, with human approval of the city. Memory (ADR 040) and
  multiple agents (ADR 041) were approved 2026-12-23. Agent evaluations were tried and removed (Jamal, 2026-12-24).
- **The build is complete (Jamal, 2026-12-24).** No further slice is planned; start nothing new without his explicit
  instruction. Known small things: *Reset* in AI Search turns semantic ranking on although the page starts with it off,
  and there are no automated tests. The indexing/RAG teaching walkthrough (`docs/indexing-anatomy.md`) is closed.

## Working agreement (how Jamal wants to work)

- Present _what will be written/changed_ and wait for his go **before** editing files.
- Surface scripts/commands as copyable blocks; **Jamal runs** scripts, provisioning
  and other state-changing commands himself. (Memory: `workflow-approval-and-scripts`.)

## Decisions taken so far (beyond the locked baseline)

- **Backend framework: FastEndpoints** (resolved the Minimal API vs FastEndpoints
  ambiguity). ADR 005 + CLAUDE.md updated.
- **Target framework: net10.0** — baseline said "ASP.NET Core 9"; kept the scaffold's
  .NET 10. All baseline docs updated 9 → 10.
- **UI: Bootstrap 5 + utility classes** (+ `bootstrap-icons`), **not Material UI**.
  Plain Bootstrap CSS in JSX, no react-bootstrap.
- **Dev model: decoupled** — API is JSON-only; Vite dev server proxies `/health` and
  `/api`. VS template's integrated SpaProxy hosting removed.
- **FastEndpoints style:** attribute routing (`[HttpGet(...)]`, `[AllowAnonymous]`),
  verb-noun class, constructor DI, co-located request/response records, `Features/<Area>/`.
- **Infra minimal-first (how it started; monitoring only at first):** each AI service
  (OpenAI/Foundry, AI Search, Cosmos, Document Intelligence, Speech, Vision, Language)
  is added in its own slice with its own RBAC. No managed identity yet — local dev uses
  the developer's `az login` identity; managed identity arrives when we host.
- **Slice 5 (see ADR 031–034):** Document Intelligence and Content Understanding run on the
  **same Foundry (AIServices) resource** — no new resource; Cosmos DB is serverless with Entra-only
  data-plane access (SQL RBAC); the invoice id is `BG|PG-<digits>_<ocr>`.
- **Slices 6–8 (see ADR 018, 035, 036):** Speech (fast transcription + TTS) and Translator run on the same
  Foundry resource with Entra tokens, no new resource or role; the only addition is the `gpt-image-2`
  deployment (Bicep). No English voice supports `role`, so the SSML uses two voices plus `style` (ADR 018
  revised). Image Studio uses fixed server-side prompts; AI Language shows the service's raw JSON.
- **Slice 3 RAG (locked):** model host **Azure AI Foundry** (`text-embedding-3-small`
  - `gpt-5-mini`); indexing via **AI Search integrated vectorization** (indexer +
    skillset: Document Layout (text, self-chunking) + AzureOpenAIEmbedding + index projections + query vectorizer);
    retrieval **hybrid + semantic reranking** (`semanticSearch 'free'`); source = the two
    **BMW Group reports** under `samples/rag-docs`; **AI Search system-assigned managed
    identity** holds Storage Blob Data Reader + Cognitive Services OpenAI User; all
    Search/Storage/Foundry data-plane access is RBAC-only. (ADR 023–028.)

## Azure (provisioned)

- Subscription: `PER-MSD-JHUSSEIN-01` (`0ad7156d-4b06-4b69-b6f3-4b5d990dd024`), Sopra Steria tenant.
- Region: **swedencentral**. Resource group: **`ai-workbench`**.
- Resources (Slice 2): `log-ai-workbench` (Log Analytics), `appi-ai-workbench` (Application Insights).
- Resources (Slice 3, deployed & verified): `staiworkbenchrjeswxql` (Storage + container
  `rag-docs`), `srch-ai-workbench-rjeswx` (AI Search, Basic, system-assigned MI),
  `aif-ai-workbench` (AI Foundry; deployments `text-embedding-3-small` + `gpt-5-mini`, both
  Succeeded; auto-created child `aif-ai-workbench-project`; the agent uses the project `workbench`, added in lab 1). RBAC assigned via Bicep.
- Slice 6 (Speech) needed no new resource: Speech runs on `aif-ai-workbench`. Slice 7 (Image Studio) added
  the `gpt-image-2` deployment (GlobalStandard, capacity 2) on the same account.
- Resources (Slice 5): `cosmos-ai-workbench-rjeswx` (Cosmos DB for NoSQL, **serverless**,
  `disableLocalAuth`; database `workbench`, container `invoices`, partition key `/id`). Document
  Intelligence and Content Understanding reuse `aif-ai-workbench`; your identity needs
  _Cognitive Services User_ there plus the Cosmos _Built-in Data Contributor_ SQL role (both via Bicep).
- App Insights connection string is stored in the API's **user-secrets**
  (`ApplicationInsights:ConnectionString`), never in the repo. RAG endpoints are under
  `Rag:*` (nonsecret).

## Solution structure (actual)

```
ai-engineer-workbench/
├─ ai-engineer-workbench.slnx          # 6 projects
├─ .claude/                            # baseline docs + this file
├─ infra/
│  ├─ main.bicep                       # RG-scoped; calls modules, exposes outputs
│  ├─ modules/monitoring.bicep         # Log Analytics + Application Insights
│  ├─ modules/storage.bicep            # Blob + rag-docs container (RBAC-only, no keys)
│  ├─ modules/foundry.bicep            # AI Foundry (AIServices) + embedding, chat & image deployments
│  ├─ modules/search.bicep             # AI Search (Basic, system-assigned managed identity)
│  ├─ modules/cosmos.bicep             # Cosmos DB (serverless, Entra-only) + workbench/invoices, pk /id
│  ├─ modules/rbac.bicep               # data-plane roles (Search-MI + dev principal; Cognitive Services User; Cosmos SQL Data Contributor)
│  └─ parameters/dev.bicepparam        # location=swedencentral, baseName=ai-workbench
├─ setup/
│  ├─ bootstrap.ps1                    # deploy, write Rag:*/AiSearch:*/Invoices:*/Images:* secrets, run seeders (-Seed rag|reviews|analyzer|agent|all|none)
│  ├─ Workbench.Setup/                 # C# console: upload data + build AI Search objects
│  │  ├─ RagSearchSeeder.cs            # RAG: PDFs → Layout skill → chunks → vectors
│  │  ├─ AiSearchSeeder.cs             # reviews: JSON array → sentiment + vectors
│  │  ├─ ImageAnalyzerSeeder.cs        # Content Understanding analyzer from image-safety-analyzer.json
│  │  └─ AgentSeeder.cs                # Developer Assistant from developer-assistant-agent.json
│  └─ Workbench.InvoiceEval/           # Slice 5a: measures prebuilt-invoice field coverage vs samples/invoices/expected.json
├─ docs/
│  ├─ setup.md                         # prerequisites + how to bootstrap/run/verify
│  ├─ indexing-anatomy.md              # study notes: indexer, skillset, index, vectorizer, PDF layout modes
│  ├─ agents-anatomy.md                # study notes: what an agent is, Agent Service vs MAF vs Responses API
│  ├─ travelworkflow-parallel.md       # the parallel travel workflow and its approval, with diagrams
│  ├─ lab-plan.md                      # the three agent labs and their results (Swedish)
│  └─ Ai Workbench.postman_collection.json
├─ samples/
│  ├─ rag-docs/                        # BMW Group report PDFs (RAG source set)
│  ├─ ai-search-synthetic/             # 2,000 fictional reviews + schema (Slice 4 source)
│  ├─ invoices/                        # 6 fictional Swedish invoice PDFs + expected.json (ground truth)
│  ├─ content understanding/           # electrician.png, the prepared image for the image analysis; shipped with the API
│  ├─ speech/                          # prepared call WAV (STT input) + story.ssml.xml (TTS input); shipped with the API
│  └─ image studio/                    # deffy.jpg, the prepared car photo; shipped with the API
├─ src/
│  ├─ Workbench.Api/                   # net10, FastEndpoints 9.0.0 + App Insights (conditional)
│  │  ├─ Program.cs                    # FastEndpoints + credential + App Insights + one Add* per slice (Rag, DeveloperAssistant, TravelPlanner, AiSearch, Invoices, ContentUnderstanding, Speech, Images, Language)
│  │  └─ Features/
│  │     ├─ Health/{GetHealth,GetReady}.cs             # /health (liveness), /ready (Entra token)
│  │     ├─ Rag/PostRagChat.cs                         # POST /api/rag/chat -> grounded answer + citations
│  │     ├─ GenerativeAi/{PostDeveloperAssistant,GetDeveloperAssistant}.cs  # ask the agent / its name and version
│  │     ├─ Travel/PostTravelPlan.cs                   # POST /api/agent-workflow/travel-plan (streams each agent step)
│  │     ├─ Travel/PostCityApproval.cs                 # POST …/travel-plan/{runId}/approval (lets a waiting run continue)
│  │     ├─ AiSearch/PostAiSearch.cs                   # POST /api/search/reviews
│  │     ├─ Invoices/{PostAnalyzeInvoice,PostInvoice,GetInvoices,GetInvoice}.cs   # analyze / save / list / get
│  │     ├─ ContentUnderstanding/{PostImageSafety,GetImageSafetySample}.cs        # custom image analyzer + prepared image
│  │     ├─ Speech/{PostTranscribe,GetCallSample,GetSsml,PostSynthesize}.cs      # STT, call audio, SSML, TTS
│  │     ├─ Images/{GetImageSample,PostChangeEnvironment}.cs # prepared photo, streamed edit
│  │     └─ Language/{GetLanguageSample,PostTranslate,PostTransliterate,PostPii}.cs # prepared texts, Translator, PII
│  ├─ Workbench.Contracts/             # net10 classlib
│  │  ├─ Rag/RagChatContracts.cs       # RagChatRequest / RagChatResponse / RagCitation
│  │  ├─ GenerativeAi/DeveloperAssistantContracts.cs
│  │  ├─ Travel/TravelContracts.cs
│  │  ├─ AiSearch/AiSearchContracts.cs # request + result records
│  │  ├─ Invoices/InvoiceContracts.cs  # Invoice, InvoiceLine, VatSummaryRow, InvoiceAnalysisResult, StoredInvoice
│  │  ├─ ContentUnderstanding/ImageSafetyContracts.cs
│  │  ├─ Speech/{TranscriptionContracts,SsmlContracts}.cs
│  │  ├─ Images/ImageContracts.cs
│  │  └─ Language/LanguageContracts.cs
│  ├─ Workbench.Infrastructure/        # net10 classlib
│  │  ├─ InfrastructureServiceCollectionExtensions.cs  # shared credential (CachedTokenCredential) + one Add* per slice
│  │  ├─ Rag/{RagOptions,RagService}.cs                # hybrid+semantic search → Foundry chat
│  │  ├─ GenerativeAi/                                 # DeveloperAssistant (loop), DeveloperTools (three tools + demo data)
│  │  ├─ Travel/                      # TravelAgents, TravelWorkflows (MAF graphs), OpenWeather (tool), TravelPlanner (runs and reports)
│  │  ├─ AiSearch/{AiSearchOptions,AiSearchService}.cs # text/vector/hybrid + semantic + filters + browse
│  │  ├─ Invoices/                                     # IInvoiceAnalyzer (Document Intelligence), InvoiceMapper, InvoiceIdentity, IInvoiceStore/CosmosInvoiceStore
│  │  ├─ ContentUnderstanding/                         # ImageSafetyAnalyzer (custom analyzer)
│  │  ├─ Speech/                                       # FastTranscriber, SsmlSynthesizer, SpeechSamples
│  │  ├─ Images/                                       # ImageEditor (gpt-image edits), ImageSamples, ImageRateLimitedException
│  │  └─ Language/                                     # TranslatorClient (translate + transliterate), PiiClient, LanguageSamples
│  └─ Workbench.Client/                # React 19 + TS + Vite + Bootstrap 5 (dark mode via data-bs-theme)
│     ├─ src/models/                   # shared types + constants (one or two files per feature)
│     ├─ src/helpers/                  # shared pure helpers (formatting, eventStream, imageStream)
│     ├─ src/pages/RagChatPage.tsx     # chat-style RAG UI (real)
│     ├─ src/pages/GenerativeAiPage.tsx # Developer Assistant: chat + tool log (real)
│     ├─ src/pages/generativeAiPageItems/ # AssistantChat, ToolExecutionLog
│     ├─ src/pages/AgentWorkflowPage.tsx # travel planner: the graph, live, sequential or parallel
│     ├─ src/pages/agentWorkflowPageItems/ # AgentCard, ApprovalForm
│     ├─ src/pages/AiSearchPage.tsx    # AI Search Lab (real)
│     ├─ src/pages/ContentPage.tsx     # switcher: Svenska fakturor | Bildanalys
│     ├─ src/pages/contentPageItems/   # InvoicesPanel, InvoiceAnalyzer, InvoiceModal, ImageSafetyPanel, ImageSafetyResult
│     ├─ src/pages/SpeechPage.tsx      # switcher: Speech to text | Text to speech (real)
│     ├─ src/pages/speechPageItems/    # SpeechToTextPanel, TextToSpeechPanel
│     ├─ src/pages/ImageStudioPage.tsx # Image Studio: original + one button + streamed result (real)
│     ├─ src/pages/AiLanguagePage.tsx  # AI Language: Arabic text, translate / transliterate, raw JSON + PII card (real)
│     ├─ src/pages/aiLanguagePageItems/# PiiPanel
│     └─ src/components/CodeBlock.tsx  # shared read-only code block (prism-react-renderer, markup | json)
```

Project references: `Api → Contracts, Infrastructure`; `Infrastructure → Contracts`;
`Workbench.Setup → (standalone console)`.
Not created yet: `tests/`.

## Verified

- `dotnet build` (solution): 0 errors / 0 warnings. Client `tsc -b && vite build`: OK.
- Bicep compiles (`az bicep build`).
- `bootstrap.ps1` ran successfully → RG + both monitoring resources created in swedencentral.
- Runtime against **real Azure**: `GET /health` → 200; `GET /ready` → 200
  `{"credentialReady":true,...}` (proves `DefaultAzureCredential` acquires an Entra token).
- **Speech and Image Studio against real Azure:** `POST /api/speech/transcribe` (transcript), `POST /api/speech/synthesize` (MP3), `POST /api/images/change-environment` all verified, plus both UIs in the browser.
- **RAG end-to-end against real Azure:** `POST /api/rag/chat` returns grounded answers with
  page-level citations and semantic reranker scores (e.g. BMW profit before tax, CO₂ targets).
  Citation snippets use **semantic captions** (the relevant passage, not the page header).
  Client `tsc -b && vite build`: OK with the chat UI.

## How to run locally (two processes, decoupled)

```powershell
dotnet run --project "src/Workbench.Api/Workbench.Api.csproj" --launch-profile https
```

```powershell
npm --prefix "src/Workbench.Client" run dev
```

Ports: API https 7240 / http 5240; Vite dev server 52327 (proxies `/health`, `/api`).
Re-provision / refresh the App Insights secret anytime with `.\setup\bootstrap.ps1`.

## Gotchas

- If the API returns 401 from Speech/Image calls although `az login` is fresh, `DefaultAzureCredential` is
  probably picking another identity (for example Visual Studio's sign-in). Start the API with
  `AZURE_TOKEN_CREDENTIALS=AzureCliCredential` to force the Azure CLI identity.

- Machine SDK is **.NET 11**, but projects target **net10.0**.
- **No `@mui/*` / `@emotion/*`** — any such reference is stale.
- Only Bootstrap **CSS** is imported; for JS widgets add `bootstrap/dist/js/bootstrap.bundle.min.js`.
- **Dark mode** is on via `data-bs-theme="dark"` on `<html>` (`index.html`). Keep pages on
  Bootstrap semantic classes (`bg-body`, `card`, `text-secondary`, `text-bg-*`) so they adapt;
  avoid hardcoded light colors.
- `Microsoft.ApplicationInsights.AspNetCore` is **v3.x** (OpenTelemetry-based): it throws at
  startup if no connection string, so App Insights is wired **only when the connection
  string is configured** (`Program.cs`). The app runs fine locally without it.
- `/ready` first call ~8 s while `DefaultAzureCredential` probes its chain, then cached.
- `bootstrap.ps1` needs `az login`; runs on Windows PowerShell 5.1 and 7+. It reads the
  deployer `oid` from the ARM access token because **Conditional Access blocks Microsoft
  Graph** here (`az ad signed-in-user` fails); pass `-PrincipalId <id>` to override.
- **Azure CLI sign-in expires after ~4 hours** (Conditional Access sign-in frequency). `az`,
  `bootstrap.ps1` and the API (via `DefaultAzureCredential`) then fail with `AADSTS70043`;
  run `az login --tenant <tenant-id>` again.
- **swedencentral model quirks:** `text-embedding-3-small` only deploys with the
  **GlobalStandard** SKU; `gpt-4o-mini` is deprecating there, so RAG uses **gpt-5-mini**.
- `gpt-5-mini` is a reasoning model: send **no** max-tokens/temperature params;
  omit them and the model uses its defaults.
- `DefaultAzureCredential` / Entra only for Azure — never keys/secrets (ADR 007).
- **Visual Studio picks its own identity.** `DefaultAzureCredential` tries the VS sign-in before
  `az`; with the wrong account Document Intelligence answers **401 "audience is incorrect"**.
  `launchSettings.json` sets `AZURE_TOKEN_CREDENTIALS=AzureCliCredential` so the API uses the
  `az login` identity (still `DefaultAzureCredential`); `Workbench.Setup` sets the same variable itself. Keep `az login` fresh (≈4 h).
- A **new role assignment takes a few minutes** to work (first 401 right after a deploy is normal).
- **Cosmos SDK needs `Newtonsoft.Json`** at runtime even with the System.Text.Json serializer
  (`AzureCosmosDisableNewtonsoftJsonCheck` is not enough: `CosmosClient` throws FileNotFound).
  It is an explicit package reference in `Workbench.Infrastructure`.
- **Cosmos data plane is not covered by normal Azure roles** — it needs the SQL role assignment
  (in `rbac.bicep`). Data Explorer works with Entra when keys are disabled.
- Stop the API in VS before building the solution from the CLI (it locks the DLLs).

## Agent Service — Developer Assistant (lab 1, complete)

**Built and verified against real Azure (2026-12-23).** `POST /api/generative-ai/developer-assistant`
(`{ question, conversationId? }`) returns `{ answer, toolExecutions[], conversationId, agentVersion }`.
`GET` on the same path returns the agent's name and latest version; the page calls it when it opens.
The agent `developer-assistant` lives in Foundry Agent Service (ADR 040): instructions and tool descriptions come from
`setup/Workbench.Setup/developer-assistant-agent.json`, created by `bootstrap.ps1 -Seed agent`. `DeveloperAssistant`
runs the loop (at most 5 rounds) and `DeveloperTools` runs the three tools (synthetic data, no arguments). Foundry
keeps the conversation for 60 days; a conversation that cannot continue gives 409.
The earlier version without memory (Chat Completions, ADR 038) is in commit `694209b`.
Package note: `Azure.AI.OpenAI` 2.1.0 builds with `Azure.AI.Projects` 3.1.0 but fails at runtime
(`MissingMethodException`), so RAG now uses `ChatClient` from the `OpenAI` package. That package and the agent package fetch a new Entra token on every call
(about 1 s with Azure CLI), so `CachedTokenCredential` keeps it until 5 minutes before it expires. No automated tests.

## Agentic Workflow — travel planner (labs 2 and 3, complete)

**Built and verified against real Azure and OpenWeather (2026-12-23).**
`POST /api/agent-workflow/travel-plan` runs a Microsoft Agent Framework workflow in the API and streams each agent's
start, answer and time as server-sent events.

- Sequential: Place → Weather → Planner. Parallel: Place → Approval → (Sights, Weather, Food) → Planner. Same steps, different edges.
- Approval (parallel only) is a MAF `RequestPort`. The stream stays open while `TravelPlanner` waits; the answer comes in
  `POST /api/agent-workflow/travel-plan/{runId}/approval` (404 if the run no longer waits). Waiting runs are in memory only
  and end after five minutes.
- In .NET the fan-in target gets one message at a time, so `PlannerStep` collects the notes (`expectedNotes`).
- The weekday comes from C#, because the model got it wrong. Each agent is told to do only its own part.
- The graph on the page is written in `agentWorkflowConstants.ts`; a new agent must be added there too.
- `OpenWeather:ApiKey` is in user-secrets (ADR 042). Without it, the plan says that there is no forecast.
- The page addresses are `/agent-service` and `/agentic-workflow`; the API addresses and code folders keep their first names.

## Slice 8 — AI Language (complete)

Azure Translator text API v3 on the Foundry custom subdomain, Entra token, **no new resource, role or
Bicep change**. `GET /api/language/sample` returns the prepared Arabic text (`السويد بلد جميل`, fixed on the
server); `POST /api/language/translate` (`from=ar&to=sv`) and `POST /api/language/transliterate`
(`language=ar&fromScript=Arab&toScript=Latn`) take no body and return `{ original, result, rawResponse }`,
where `rawResponse` is the service's own JSON (pretty-printed). Real answers: **Sverige är ett vackert land** and
**al-swid balad jamil** (the input was first `وزارة الصحة`, which gave Hälsoministeriet / Wizarat al-sihha, not the
plan's guesses; Jamal then changed it; ADR 019/036). UI: `AiLanguagePage.tsx` (Arabic text right-to-left, two buttons, one result card each with
the raw JSON in the shared `CodeBlock`; buttons are disabled while a call runs). `XmlCodeBlock` became
`components/CodeBlock.tsx` with a `language` prop (`markup` | `json`) and Speech uses it too. Verified:
API 200 for all three, both cards in the browser, SSML block in Speech unchanged. Not tested: other
languages or long text; no automated tests.

**PII (added later, ADR 037).** `POST /api/language/pii` (no body) runs Azure AI Language `analyze-text`
`PiiEntityRecognition` (api-version 2023-04-01, `language=sv`, `stringIndexType=Utf16CodeUnit` so offsets
index a JS string) on one fixed Swedish text with only fictional data (`LanguageSamples.SwedishPiiText`;
`GET /api/language/sample` now returns `{ text, piiText }`). Returns `{ original, redactedText, entities[], rawResponse }`.
Verified: Person (100 %), Email (80 %), PhoneNumber (97 %), Address `Storgatan 12` (99 %), and the personnummer
comes back as **both** `SENationalID` and `SETaxIdentificationNumber` (85 %); the phone entity includes the
full stop after the number (service behaviour, shown as is). The same text in English gives
`EUSocialSecurityNumber` instead and the address with the city. UI: `aiLanguagePageItems/PiiPanel.tsx` (the text, an entity table with category badge and confidence, the
service's redacted text). A version with highlighted spans and the raw JSON was built and then removed at
Jamal's request; the API still returns `rawResponse` and the offsets.

## Slice 7 — Image Studio (complete)

Prepared photo `samples/image studio/deffy.jpg` (Land Rover Defender, 1920x1280), linked into the API as
`Assets/images`. `GET /api/images/sample` and `POST /api/images/change-environment` (no body; **fixed prompt** in
`ImageEditor`, by Jamal's choice, so nothing is improvised in the demo). The edit calls
`{endpoint}/openai/deployments/gpt-image-2/images/edits?api-version=2025-04-01-preview` with an Entra
token (cognitiveservices scope), size 1536x1024. It kept model, colour, wheels, badges and number plate. Bicep:
`gpt-image-2` deployment (version 2026-04-21, GlobalStandard, capacity 2 = the swedencentral quota; first deployed with
1); `bootstrap.ps1` writes `Images:Deployment`. UI: `ImageStudioPage.tsx` (original, one button, result; the button is
disabled while a call runs). A second button for background removal was built and then removed on 2026-12-23 at Jamal's
request.

**Streaming (2026-12-23).** `change-environment` sends `stream=true` and `partial_images=3` to the model and forwards each
image as a server-sent event `{ image, preview }` (`preview` 1–3, null = finished). `readImageStream` reads it in the
browser. Rate-limit errors come before the stream starts, so they are still a normal 429. Leaving the page aborts the
request. Verified in the browser through the Vite proxy: previews after 17, 23 and 32 s, finished after 35 s. The model
may send fewer previews.

**Limits.** Each call takes 30–50 s. With capacity 1 the model rate limit was tight: a second call within
about half a minute got HTTP 429 (`RateLimitReached`); the API turns it into 429 + `Retry-After` and a
message the UI shows. Capacity was then raised to 2 (the quota maximum; re-run `bootstrap.ps1` to apply it);
not yet measured with 2. Image results are not deterministic. The generated PNG carries C2PA content credentials.
Price per image not checked. No automated tests.

## Slice 6 — Speech (complete)

### 6a — Speech-to-text

`POST /api/speech/transcribe` (no body; the audio is the prepared `samples/speech/stt-sample -
warranty.wav`, linked into the API as `Assets/speech`) sends the audio to Azure Speech **fast
transcription** (REST `2025-10-15`, Entra token on the Foundry custom subdomain, no new resource or
role) and returns `{ text, confidence }`. No language model is involved. The earlier structured
extraction and `CheckWarranty` tool call were removed on 2026-12-22 (ADR 004 revised). Files:
`Features/Speech/PostTranscribe.cs`, `Infrastructure/Speech/*` (`FastTranscriber`, `SpeechSamples`),
`Contracts/Speech`. UI: see "STT UI" below. No automated tests.

### 6b — SSML text-to-speech

`GET /api/speech/ssml` returns the prepared `samples/speech/story.ssml.xml`; `POST /api/speech/synthesize`
(no body, SSML always from the file) sends it to Speech (`{endpoint}/tts/cognitiveservices/v1`, Entra
token, MP3 24 kHz) and returns `audio/mpeg`. **No English voice supports `role`** (voices/list for
swedencentral: only four zh-CN voices have a RolePlayList; the docs agree; unsupported attributes are
silently ignored, which Jamal heard with the course's JennyNeural sample). So the story uses
`en-US-JaneNeural` (narrator, plus the girl with `excited`/`whispering` and raised pitch) and
`en-US-DavisNeural` (father, `friendly`/`hopeful`); every style comes from voices/list (ADR 018 revised).
Gotcha: the TTS endpoint needs a `User-Agent` header (HttpClient sends none → 400) and plain
`application/ssml+xml` content type. UI: `SpeechPage` switcher (Speech to text | Text to speech) with
`speechPageItems/TextToSpeechPanel.tsx` (read-only SSML block, **Speak out** button, `<audio controls>`;
audio is a blob, not stored). Verified: API 200 with
238 KB MP3, UI plays it (39.8 s). Voices accepted by Jamal.

### STT UI

`SpeechToTextPanel.tsx` (default tab): a player for the prepared call (`GET /api/speech/call-sample`, the WAV), a _Transkribera_ button and a result card with transcript + confidence badge. The SSML block in the TTS tab uses the shared `components/CodeBlock.tsx` (`prism-react-renderer`, VS Code Dark theme; the only added UI dependency). Verified in the browser against real Azure.

## Slice 5 — Content (complete)

Built in sub-slices with review between; all verified against real Azure.

**5a — Evaluation.** `setup/Workbench.InvoiceEval` runs `prebuilt-invoice` over six fictional Swedish
invoices (`samples/invoices`, generated once; ground truth in `expected.json`: Bankgiro, Plusgiro,
no-OCR, credit note, 18 lines / three VAT rates, both accounts). Result: supplier, VAT number,
invoice number, dates, customer, subtotal, total and every line 6/6. **Not prebuilt fields:**
Bankgiro/Plusgiro/OCR (they come back as key-value pairs, 100%, but the plain text is column-layout
so label-regex on text is unreliable) and `TaxDetails` (never filled; `TotalTax` often missing).
Caveat: the samples are clean synthetic PDFs, so real invoices will be worse. No custom model needed
for a demo.

**5b — Mapping + identity.** `POST /api/invoices/analyze` (multipart `file`, PDF/PNG/JPG ≤10 MB,
read in memory, never stored). `InvoiceMapper` maps the result, derives the VAT summary from the
lines and validates; `InvoiceIdentity` extracts Bankgiro/Plusgiro/OCR from the key-value pairs
(inline-text regex as fallback). Outcome is `Ok` only when there are no issues; `NeedsReview` for:
missing/ambiguous account (both BG and PG), missing or multiple OCR, OCR failing the Luhn check,
missing invoice number/supplier/total/lines, a line without VAT rate, or arithmetic off by >0.05.
The content checks live in `InvoiceValidator`, which runs on analyze **and** again on save.
Id = `BG-<digits>_<ocr>` / `PG-<digits>_<ocr>`; null when identity is unresolved.

**5c — Cosmos.** `POST /api/invoices` (re-derives the id server-side; 400 on mismatch, bad OCR or
missing identity or any validation issue; 409 on duplicate), `GET /api/invoices` (newest first, max 100) and
`GET /api/invoices/{id}`. Documents are `{ id, savedAt, invoice }`; `Create`, not upsert, so
Cosmos enforces uniqueness. **Only `Ok` invoices can be saved** (Jamal's decision): the API re-runs
`InvoiceValidator` on save and returns 400 otherwise, and the UI disables Spara for `NeedsReview`.
Only structured data is stored (ADR 013). No delete endpoint (delete in Data Explorer if needed).

**5d — UI.** Content page switcher; `InvoicesPanel` (owns the fetches, the table and the modal) +
`InvoiceAnalyzer` (upload → analyze → review → save; calls panel functions via props) +
`InvoiceModal` (all fields, lines, VAT summary, totals). Swedish copy, dark-mode safe.

**5e — Image analysis (replaced handwriting 2026-12-22, ADR 039).** Custom Content Understanding analyzer
`workbench_image_safety` (four fields, `setup/Workbench.Setup/image-safety-analyzer.json`), created with
`bootstrap.ps1 -Seed analyzer`. `POST /api/content/image-safety` (no body) analyses the prepared image. Verified
against real Azure and in the browser: about 7 s, and all three runs listed the missing insulating gloves as the first
hazard. `gpt-5-mini` version 2025-08-07 works. The wording varies between runs. No automated tests.

**Known limits.** Invoice results are optimistic (synthetic inputs); the key-value-pairs feature is a
billed add-on (price not checked); no automated tests exist; the invoice layer has no delete.

## Slice 3 — RAG (complete)

Built one bite at a time with review/verification between; all four done:

1. **Bicep — DONE, deployed & verified.** Storage (+ container `rag-docs`), Azure AI
   Foundry (AIServices + embedding & chat deployments), AI Search (Basic, system-assigned
   MI), and RBAC. `bootstrap.ps1` resolves `principalId` from the ARM token `oid` claim
   (Graph is blocked by Conditional Access here), deploys, and writes nonsecret endpoints
   to API user-secrets. Jamal runs the deploy.
2. **Seed/indexing — DONE, verified.** `setup/Workbench.Setup` (C#) uploads the BMW PDFs to Blob and
   creates data source → index (with vectorizer) → skillset (Document Layout text-mode chunking,
   AzureOpenAIEmbedding, index projections) → indexer, then runs the indexer. Verified against real
   Azure: 363 chunks, indexer success (2/2 docs, 0 failed), `page` populated via `locationMetadata`.
   Requires Search API version `2026-11-01-preview` (text-mode layout properties).
3. **Runtime API — DONE, verified end-to-end.** `Features/Rag/PostRagChat.cs`; hybrid + semantic
   query (the vectorizer embeds the question) → Foundry chat → answer + citations (file + page).
   Registers `SearchClient` + Foundry chat client; contracts in `Workbench.Contracts`. Verified:
   grounded answer with page citations and semantic reranker scores.
4. **UI — DONE.** Chat-style `RagChatPage.tsx`: conversation thread (user/answer bubbles),
   composer pinned at the bottom, example-question starters, a "Thinking…" indicator, and a
   collapsible **Sources** list per answer (file · page · score · caption). Calls
   `POST /api/rag/chat` via the Vite proxy. Each question is answered independently (the API
   is stateless — no multi-turn memory, by design for this slice).

**Runtime note:** citation snippets come from Azure AI Search **semantic captions**
(`QueryCaption(Extractive)` in `RagService`) — the relevant passage, not the chunk's opening
page-header band. No re-index was needed. Markdown output mode was deliberately **not** used:
it would lose per-section `pageNumber` (undocumented in markdown mode) and the character-based
`chunkingProperties` (text-mode only), re-breaking page citations and chunk sizing.

## Slice 4 — AI Search

**Data.** `samples/ai-search-synthetic/ai-search-reviews.json`: 2,000 invented reviews, ten
European cities, eleven main categories (restaurants also carry a cuisine, some `Halal`). Fields:
`id, businessId, businessName, city, categories[], rating, date, review, useful`. Written by Claude
agents; the generator was a one-off and is not kept.

1. **Seed/indexing.** `bootstrap.ps1 -Seed reviews` uploads the file to the `reviews` blob
   container and builds `reviews-*` objects: JSON-array data source → index (vectorizer +
   semantic) → skillset (V3 Sentiment + AzureOpenAIEmbedding) → indexer. The key is mapped with
   `base64Encode`; `date` is a string. A normal seed is non-destructive: an unchanged file is not uploaded again (MD5 check) and the
   indexer skips what it has processed. `-Rebuild` drops and recreates the indexer and index
   (needed after changing fields). Both seeders (RAG and reviews) fail the run if the indexer
   ends in anything but success, reports failed items, or the index has the wrong document count.
   Run against Azure with `-Rebuild` on 2026-12-13: indexer `success`, 2,000/2,000 items, 0 failed.
   **Still unverified:** that a second _normal_ seed processes 0 items (the non-destructive path).
2. **API.** `POST /api/search/reviews`. Text = BM25, Vector = `VectorizableTextQuery`, Hybrid =
   both (RRF). Semantic reranking is optional (`semantic` flag) and works in all three modes; for Vector the query text is passed as `SemanticQuery`. OData filters: city, category, cuisine,
   sentiment, min/max rating. Empty query + filter = browse, best rated first.
3. **UI.** `AiSearchPage.tsx`: always-visible example questions (English and Swedish), Reset, mode switcher,
   a Semantic ranking switch (off by default), filters (cuisine appears for Restaurants), result
   cards, Search Pipeline viz (Query → Filter → BM25 / Vectorize → Fusion → Semantic rerank → Results;
   the filter is applied before ranking, and Semantic rerank is greyed when the switch is off). App-wide max
   width 1200 (`AppLayout`).

**What the demo shows.** Swedish questions find English reviews by meaning; the English examples (e.g. "Close to tourist attractions") show BM25 matching only literal words ("close", "to") until semantic ranking is switched on. Semantic reranking
matches the topic, not whether the experience was good or bad, so use the rating or sentiment
filter for that. Reranker scores are low (about 1–2 of 4) for these cross-language queries.

**Known limits / open.**

- **Sentiment vs rating — fixed.** Before (2026-12-12): 76 of 1,280 reviews with 4-5 stars were
  labelled negative and 6 of 400 with 1-2 stars positive (4.1% of 2,000). Not an indexing error (no
  shifted labels): the Azure sentiment model scores each sentence and derives the document label, so
  terse, fact-heavy reviews with one stray word ("tiny", "regret nothing", "lovely", "A joke.") flip.
  Those 82 reviews were reworded with an explicit evaluative sentence (ids and ratings unchanged).
  After the `-Rebuild` reseed (2026-12-13), measured on the deployed index with the same two filtered
  count queries: **1 of 1,280** (rating >= 4 and negative) and **0 of 400** (rating <= 2 and positive),
  i.e. 0.05% instead of 4.1%. Distribution over all 2,000: 1,047 positive, 438 negative, 384 mixed,
  131 neutral
- Semantic ranking on Vector uses the query text as `SemanticQuery`; rerank scores for the same
  query differ between modes because the candidate sets differ.
