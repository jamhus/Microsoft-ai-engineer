# Current State — AI-103 Workbench

> Resume pointer for a fresh session. Read the baseline first (`project-plan.md`,
> `ARCHITECTURE_DECISIONS.md`, `CLAUDE.md`), then this file for where we actually are.
> **Keep this file updated at the end of each slice.**

_Last updated: 2026-12-06_

## Where we are
- **Slice 1 — Foundation (step 1): COMPLETE & verified.** Committed + pushed
  (`a2e001f`, `4bd9479`).
- **Slice 2 — Infrastructure, minimal (step 2): COMPLETE & verified against real
  Azure.** `/ready` returns `credentialReady: true`. **Not yet committed.**

## Working agreement (how Jamal wants to work)
- Present *what will be written/changed* and wait for his go **before** editing files.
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
- **Infra minimal-first:** Bicep provisions ONLY monitoring now. Each AI service
  (OpenAI/Foundry, AI Search, Cosmos, Document Intelligence, Speech, Vision, Language)
  is added in its own slice with its own RBAC. No managed identity yet — local dev uses
  the developer's `az login` identity; managed identity arrives when we host.

## Azure (provisioned)
- Subscription: `PER-MSD-JHUSSEIN-01` (`0ad7156d-4b06-4b69-b6f3-4b5d990dd024`), Sopra Steria tenant.
- Region: **swedencentral**. Resource group: **`ai-workbench`**.
- Resources: `log-ai-workbench` (Log Analytics), `appi-ai-workbench` (Application Insights).
- App Insights connection string is stored in the API's **user-secrets**
  (`ApplicationInsights:ConnectionString`), never in the repo.

## Solution structure (actual)
```
ai-engineer-workbench/
├─ ai-engineer-workbench.slnx          # 4 projects
├─ .claude/                            # baseline docs + this file
├─ infra/
│  ├─ main.bicep                       # RG-scoped; calls modules, exposes outputs
│  ├─ modules/monitoring.bicep         # Log Analytics + Application Insights
│  └─ parameters/dev.bicepparam        # location=swedencentral, baseName=ai-workbench
├─ setup/
│  └─ bootstrap.ps1                    # idempotent: ensure RG, deploy, store conn string
├─ docs/
│  └─ setup.md                         # prerequisites + how to bootstrap/run/verify
├─ src/
│  ├─ Workbench.Api/                   # net10, FastEndpoints 9.0.0 + App Insights (conditional)
│  │  ├─ Program.cs                    # FastEndpoints + shared credential + optional App Insights
│  │  └─ Features/Health/
│  │     ├─ GetHealth.cs               # GET /health -> 200 (liveness)
│  │     └─ GetReady.cs                # GET /ready  -> acquires Entra token (readiness)
│  ├─ Workbench.Contracts/             # net10 classlib (empty, for API contracts)
│  ├─ Workbench.Infrastructure/        # net10 classlib
│  │  └─ InfrastructureServiceCollectionExtensions.cs  # shared DefaultAzureCredential singleton
│  └─ Workbench.Client/                # React 19 + TS + Vite + Bootstrap 5, 6 placeholder pages
```
Project references: `Api → Contracts, Infrastructure`; `Infrastructure → Contracts`.
Not created yet (future slices): `samples/`, `tests/`.

## Verified
- `dotnet build` (solution): 0 errors / 0 warnings. Client `tsc -b && vite build`: OK.
- Bicep compiles (`az bicep build`).
- `bootstrap.ps1` ran successfully → RG + both monitoring resources created in swedencentral.
- Runtime against **real Azure**: `GET /health` → 200; `GET /ready` → 200
  `{"credentialReady":true,...}` (proves `DefaultAzureCredential` acquires an Entra token).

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
- Machine SDK is **.NET 11**, but projects target **net10.0**.
- **No `@mui/*` / `@emotion/*`** — any such reference is stale.
- Only Bootstrap **CSS** is imported; for JS widgets add `bootstrap/dist/js/bootstrap.bundle.min.js`.
- `Microsoft.ApplicationInsights.AspNetCore` is **v3.x** (OpenTelemetry-based): it throws at
  startup if no connection string, so App Insights is wired **only when the connection
  string is configured** (`Program.cs`). The app runs fine locally without it.
- `/ready` first call ~8 s while `DefaultAzureCredential` probes its chain, then cached.
- `bootstrap.ps1` needs `az login`; runs on Windows PowerShell 5.1 and 7+.
- `DefaultAzureCredential` / Entra only for Azure — never keys/secrets (ADR 007).

## Next slice (do NOT start without Jamal's explicit go)
**Step 3 — RAG:** pre-indexed PDF in Blob, retrieval from Azure AI Search, grounded
answer + citations, React chat UI. Needs its own Azure resources (Storage, AI Search,
an Azure OpenAI/Foundry model) provisioned via Bicep + a data-plane seed step, each with
RBAC. Design with Jamal before coding; one slice at a time.
