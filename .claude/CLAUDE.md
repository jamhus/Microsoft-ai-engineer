# Claude Code — Repository Instructions

## Mandatory reading
Before planning or editing code, read in this order:
1. `project-plan.md`
2. `ARCHITECTURE_DECISIONS.md`
3. This file (`CLAUDE.md`)

These are the locked AI-103 Workbench baseline. If they conflict or a technical constraint makes a decision impossible, **stop and explain**. Do not silently choose a different architecture.

## Roles
- Jamal owns scope, architecture and acceptance.
- Design and learning happen with Jamal before each implementation ticket.
- You are the implementation agent, not the autonomous product architect.

## Working protocol for every ticket
1. Inspect relevant existing code and read the matching plan/ADR sections.
2. Explain the proposed file changes and any technical choices requiring approval.
3. Implement **only the assigned ticket/slice**.
4. Run relevant .NET/frontend builds and tests; fix failures caused by your work.
5. When Azure access is available, verify the actual service flow. If unavailable, clearly distinguish unverified integration from completed work.
6. Summarize changed files, tests, Azure setup/permissions needed, and remaining limitations.
7. **STOP. Do not start the next slice without an explicit instruction.**

A compiling placeholder is not an end-to-end completed slice. Never claim a real Azure test was performed if it was not.

## Architecture constraints
- React + TypeScript + Vite + Bootstrap 5 (utility classes); ASP.NET Core 10 with FastEndpoints.
- Feature-oriented vertical slices in API. Separate Azure SDK integration in Infrastructure where useful.
- Use `DefaultAzureCredential` for Azure clients; no API keys, connection strings or hardcoded secrets.
- Bicep handles resources/RBAC; setup code handles indexes/seeds; runtime only consumes existing infrastructure.
- No unnecessary abstractions, generic repositories, CQRS/MediatR, additional frameworks or new databases.
- Exactly eight navigation pages, in order: AI Search, RAG, Agent Service, Agentic Workflow, Content, AI Language, Speech, Image Studio (`/search` is the start page).
- Invoice original files are **never persisted**. Only structured invoice objects go into Cosmos.
- No AI-200 scope additions.

## Client code conventions
- Arrow functions everywhere (components, handlers, helpers); no `function` declarations.
- Shared types and constants live in `src/models`, named per feature (`ragTypes.ts`, `aiSearchConstants.ts`, …).
- Shared pure helpers (formatting, class mapping, error parsing) live in `src/helpers`.
- When a page outgrows one file, its sub-components go in `src/pages/<page>PageItems/` (for example `contentPageItems/`). Add further subfolders there if a component needs to break things out.
- No `// eslint-disable`. Follow the React hooks rules: effects stay synchronous and fetch through an inner async function with an `AbortController`; to refetch, change state the effect depends on.
- A parent that owns the server calls passes them to child components as props; children call them and own only their own UI state.
- Dark mode: use Bootstrap semantic classes (`card`, `table`, `text-secondary`, `text-bg-*`), never hardcoded light colors.

## Implementation order
1. Foundation: create solution/projects, React shell and six placeholder routes, local connectivity, `/health`; **no Azure implementation or Bicep deployment yet**.
2. Infrastructure/bootstrap: Bicep, role assignments, credential registration, setup tooling and readiness checks.
3. RAG: pre-indexed BMW report set in Blob; Azure AI Foundry models; AI Search integrated vectorization; hybrid + semantic retrieval; grounded answer/citations; React chat UI.
4. AI Search: synthetic reviews, Text/Vector/Hybrid retrieval and optional semantic reranking, filters and visual pipeline.
5. Content: advanced Swedish invoices (prebuilt-invoice evaluation, mapping, Cosmos, duplicate prevention, table/modal) plus image analysis (Content Understanding).
6. Speech: prepared STT (audio in, transcript out); then SSML TTS with voices and styles (no English voice supports `role`, ADR 018).
7. Image Studio: car environment change.
8. AI Language: translate and transliterate prepared Arabic text, and PII detection on a prepared Swedish text.
9. Polish: loading/errors, logging, docs and demo readiness.

## First ticket — foundation only
Before code, briefly describe solution structure and project references. Then:
- Create `Workbench.Api`, `Workbench.Contracts`, `Workbench.Infrastructure` and React `Workbench.Client`.
- Add ASP.NET Core 10 `GET /health` (FastEndpoints) returning HTTP 200.
- Configure local React -> API development connectivity.
- Create Bootstrap 5 navigation and six placeholder pages.
- Build backend and frontend and report results.
- Do not implement AI integrations, provisioning, seed scripts, invoice persistence or future slices yet.
- Stop for review.

## Source of truth
`project-plan.md` defines what to build and the bootstrap sequence. `ARCHITECTURE_DECISIONS.md` defines immutable constraints until approved otherwise. This file defines how Claude must work.
