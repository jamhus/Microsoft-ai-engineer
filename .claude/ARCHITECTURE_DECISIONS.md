# Architecture Decisions — Locked Baseline

Change an accepted decision only after explicit discussion and approval by Jamal. Brainstorming does not modify this document.

| ADR | Decision                                                                                                                                                                                                          | Status   |
| --- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------- |
| 001 | Developer-oriented AI-103 learning/demo workbench, not a business product                                                                                                                                         | Accepted |
| 002 | Exactly seven pages in order: AI Search, RAG Chat, Generative AI (added 2026-12-22), Content, Speech, Image Studio, AI Language (AI Search first, with `/search` as the start page, by Jamal's later choice)                                                                                                                       | Accepted |
| 003 | Content switcher: image analysis with Content Understanding (replaced handwriting 2026-12-22) + advanced Swedish invoice Document Intelligence; no separate basic invoice demo                                                                              | Accepted |
| 004 | Speech switcher: prepared STT (audio in, transcript out; the earlier structured output + local warranty tool call was removed), and visible SSML/TTS | Accepted (revised 2026-12-22) |
| 005 | React + TypeScript + Vite + Bootstrap 5 (utility classes); ASP.NET Core 10 with FastEndpoints                                                                                                                     | Accepted |
| 006 | Feature-oriented vertical slices; avoid unnecessary CQRS/MediatR/generic layers                                                                                                                                   | Accepted |
| 007 | All Azure runtime/setup clients use DefaultAzureCredential / Entra auth; never silently use keys                                                                                                                  | Accepted |
| 008 | Bicep provisions Azure resources, model deployments where supported, identities and RBAC                                                                                                                          | Accepted |
| 009 | Code-based idempotent setup configures data plane, Search indexes and seed assets                                                                                                                                 | Accepted |
| 010 | One bootstrap workflow targets any subscription with adequate permissions, quotas and service availability                                                                                                        | Accepted |
| 011 | RAG PDF is pre-stored/indexed; no upload/indexing in RAG UI                                                                                                                                                       | Accepted |
| 012 | AI Search Lab uses 2,000 fictional European tourist reviews (ten cities, eleven categories); retrieval Text/Vector/Hybrid, optional semantic reranking (a UI switch) on Text, Vector and Hybrid | Accepted |
| 013 | Invoice upload is transient; persist only structured invoice object in Cosmos DB, never original binary/Blob/Base64                                                                                               | Accepted |
| 014 | Invoice identity derives deterministically from normalized Bankgiro/Plusgiro + OCR; reject/flag missing or ambiguous identity                                                                                     | Accepted |
| 015 | Cosmos persistence scoped to invoices; no chat history or other generated demo-result persistence                                                                                                                 | Accepted |
| 016 | Begin Swedish invoice extraction with prebuilt-invoice; consider custom model only after testing actual field coverage                                                                                            | Accepted |
| 017 | Prepared car image and prepared speech audio; no unnecessary upload UI                                                                                                                                            | Accepted |
| 018 | SSML demo uses two voices (Jane narrates and plays the girl, Davis is the father) with `mstts:express-as` styles listed by the voices/list API; **no English voice supports `role`** (only four zh-CN voices do; verified in swedencentral and in the docs), so the role-based delivery in the original decision is replaced by voices + styles; the SSML is a prepared file (`samples/speech/story.ssml.xml`) | Accepted (revised 2026-12-13) |
| 019 | AI Language demonstrates actual translation vs transliteration service responses                                                                                                                                  | Accepted |
| 020 | Application Insights/ILogger for basic observability; no custom monitoring portal                                                                                                                                 | Accepted |
| 021 | No AI-200 scope creep: only infrastructure naturally required by this workbench                                                                                                                                   | Accepted |
| 022 | Jamal and Copilot design/learn each slice; Claude implements precise tickets; review and real Azure verification before proceeding                                                                                | Accepted |
| 023 | RAG model host is Azure AI Foundry (AIServices account), Entra-only; embedding + chat deployments via Bicep                                                                                                       | Accepted |
| 024 | RAG indexing uses Azure AI Search integrated vectorization (data source + skillset: Document Layout skill in text mode with built-in chunking + AzureOpenAIEmbedding + index projections + indexer + query vectorizer); no custom chunking/embedding pipeline for RAG | Accepted |
| 025 | RAG retrieval is hybrid (BM25 + vector) + semantic reranking (semanticSearch 'free'); the interactive retrieval-mode comparison stays in Slice 4                                                                  | Accepted |
| 026 | RAG source is a prepared document set — the two BMW Group reports (2022, ESG 2024) under samples/rag-docs — pre-indexed via setup; clarifies ADR 011 "single PDF"; still no UI upload/runtime indexing               | Accepted |
| 027 | Azure AI Search uses a system-assigned managed identity with Storage Blob Data Reader + Cognitive Services OpenAI User; Search/Storage/Foundry data-plane access is RBAC-only (disableLocalAuth, no keys)         | Accepted |
| 028 | RAG models: text-embedding-3-small (embeddings) + gpt-5-mini (chat). gpt-4o-mini was dropped (deprecating in swedencentral); text-embedding-3-small requires the GlobalStandard SKU there                          | Accepted |
| 029 | AI Search Lab (Slice 4): 2,000 fictional European tourist reviews seeded as a **JSON-array** blob and indexed with a **V3 Sentiment skill** + AzureOpenAIEmbedding (integrated vectorization). Runtime compares Text / Vector / Hybrid retrieval, with optional semantic reranking (a UI switch) on Text, Vector and Hybrid; city/category/cuisine/sentiment/rating filters; empty query = filter-only browse. Reuses the AI Search + Foundry + AIServices resources (no new resource) | Accepted |
| 030 | UI is dark-mode by default via Bootstrap `data-bs-theme="dark"` on `<html>`; pages use Bootstrap semantic color classes so they adapt (no hardcoded light colors)                                                    | Accepted |
| 031 | Document Intelligence (prebuilt-invoice) and Content Understanding run on the existing Foundry AIServices resource — no new resource; the dev identity gets Cognitive Services User; Entra-only (Slice 5) | Accepted |
| 032 | Invoice extraction uses prebuilt-invoice with the key-value-pairs feature (a billed add-on; price not checked) for Bankgiro/Plusgiro/OCR, which are not prebuilt fields, with inline-text regex as fallback; the VAT summary is derived from the lines; checks beyond ADR 014: OCR must pass Luhn, and subtotal/VAT/total must agree within 0.05; outcome is Ok only without issues, otherwise NeedsReview; id = `BG\|PG-<digits>_<ocr>` (refines ADR 014/016) | Accepted |
| 033 | Cosmos DB for NoSQL: serverless, disableLocalAuth, Built-in Data Contributor SQL role via Bicep; database `workbench`, container `invoices`, partition key `/id`; create (not upsert) so a 409 is the duplicate guard; **only invoices with outcome Ok can be saved** — the API re-validates on save and refuses NeedsReview (implements ADR 013–015) | Accepted |
| 034 | Handwriting with Content Understanding prebuilt-read | Removed 2026-12-22 by Jamal, replaced by ADR 039 |
| 035 | Image Studio uses a `gpt-image-2` deployment (Bicep, GlobalStandard, capacity 2 = the swedencentral quota) on the Foundry resource via `POST /openai/deployments/{d}/images/edits` with an Entra token; the prompt is fixed on the server (no free text in the demo); background removal was removed 2026-12-23 by Jamal; the prepared photo is `samples/image studio/deffy.jpg`, shipped as an asset; nothing is stored (refines ADR 017). The environment change streams up to three previews and the finished image to the page as server-sent events (added 2026-12-23) | Accepted |
| 036 | AI Language uses Azure Translator text API v3 on the Foundry custom subdomain with an Entra token (no new resource or role): translate Arabic → Swedish and transliterate Arabic script → Latin (`Arab` → `Latn`) on one fixed Arabic input (`السويد بلد جميل`); the UI shows the result and the service's raw JSON response; the input is "Sweden is a beautiful country"; real output can differ from what one expects (`Sverige är ett vackert land`, `al-swid balad jamil`), which is why nothing is hardcoded (implements ADR 019) | Accepted |
| 037 | AI Language also shows PII detection: Azure AI Language `analyze-text` (`PiiEntityRecognition`, api-version 2023-04-01, `language=sv`, `stringIndexType=Utf16CodeUnit`) on the same Foundry resource and Entra token; one fixed Swedish text with only fictional personal data (made-up name, example.com address, a number from the range reserved for fiction, a test personnummer); the UI lists category and confidence in a table and shows the service's redacted text (no highlighting and no raw JSON for PII, Jamal's choice; the API still returns `rawResponse`); entities are shown as the service returns them (a personnummer comes back as both `SENationalID` and `SETaxIdentificationNumber`); no storage (ADR 017, 019, 036) | Accepted |
| 038 | Generative AI page = Developer Assistant: OpenAI chat tool calling on the existing `gpt-5-mini` deployment with three read-only .NET tools (`GetBuildStatus`, `GetRecentDeployments`, `GetOpenIncidents`) over fixed synthetic in-memory data. Full cycle (request → tool calls → .NET dispatch → results by call id → answer), at most 5 model rounds; the tools take no arguments and an unknown tool name is refused; the UI shows the chat and a tool log that separates what the model requested from what .NET did. Stateless, nothing stored, no Agent Service and no warranty/support scenario | Accepted |
| 039 | Image analysis uses a custom Content Understanding analyzer (`workbench_image_safety`, base `prebuilt-image`, `gpt-5-mini`) with four fields (scene, equipment, observed facts, potential hazards), created by setup code (`-Seed analyzer`) from a JSON file. The UI shows the possible hazards as a warning, starting with missing insulating gloves, and the visible facts separately. Hazards are worded as possible; no recommendations field, no compliance verdict, one prepared image, nothing stored | Accepted |

> ADR 011 remains in force (pre-indexed, no UI upload); ADR 026 clarifies the source is the BMW report set, not a single file.

## Responsibility boundaries

```text
Bicep      -> Azure control plane: resources, settings, identities, RBAC
Setup code -> data plane: Search indexes, vectors, seeds, analyzers
API        -> runtime orchestration, SDK calls, transient invoice processing
React      -> UI and HTTP calls to API only
```

## Identity and portability notes

- Local: developer identity via `DefaultAzureCredential` (Azure CLI/IDE as configured).
- Hosted: managed identity with scoped roles.
- Cosmos for NoSQL data-plane role assignments require deliberate handling, not an assumption that ordinary Azure resource roles suffice.
- Role propagation, regional availability, quota and subscription permissions can block bootstrap; report them explicitly.
- Never use API keys, secrets or connection strings as fallback to make a demo work.

## Learning and scope guardrails

- The goal is understanding how each Azure service works, not maximum autonomous code output.
- One slice at a time. Architecture decisions happen before coding; real service validation and code review happen after.
- Prefer simple, transparent feature code. Do not introduce Agent Service, Redis, Service Bus, AKS, KEDA, PostgreSQL, generic repository patterns, extra databases or CI/CD without a new explicit decision.
- No new pages or features from brainstorming alone.
