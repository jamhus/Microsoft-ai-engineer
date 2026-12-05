# Current State — AI-103 Workbench

> Resume pointer for a fresh session. Read the baseline first (`project-plan.md`,
> `ARCHITECTURE_DECISIONS.md`, `CLAUDE.md`), then this file for where we actually are.
> **Keep this file updated at the end of each slice.**

_Last updated: 2026-12-06_

## Where we are
**Foundation slice (implementation order step 1) is COMPLETE and verified.** Nothing
is committed yet — all files are untracked on `main`. No Azure code, no Bicep, no
seed, no persistence (correct for this stage).

## Decisions taken so far (beyond the locked baseline)
- **Backend framework: FastEndpoints** (resolved the Minimal API vs FastEndpoints
  ambiguity in the docs). ADR 005 + CLAUDE.md updated.
- **Target framework: net10.0** — baseline originally said "ASP.NET Core 9"; Jamal
  chose to keep the scaffold's .NET 10. All baseline docs updated 9 → 10.
- **UI: Bootstrap 5 + utility classes** (+ `bootstrap-icons`), **not Material UI**.
  Plain Bootstrap CSS in JSX, no react-bootstrap. ADR 005 + CLAUDE.md + project-plan
  updated. (See also the saved memories `workbench-ui-bootstrap5`,
  `fastendpoints-endpoint-style`.)
- **Dev model: decoupled** — API is a JSON-only service; the Vite dev server proxies
  `/health` and `/api` to it. VS template's integrated SpaProxy hosting was removed.
- **FastEndpoints style:** attribute routing (`[HttpGet(...)]`, `[AllowAnonymous]`),
  verb-noun endpoint class, constructor DI, co-located request/response records,
  `Features/<Area>/` folders.

## Solution structure (actual)
```
ai-engineer-workbench/
├─ ai-engineer-workbench.slnx          # 4 projects
├─ .claude/                            # baseline docs + this file
├─ src/
│  ├─ Workbench.Api/                   # net10, FastEndpoints 9.0.0
│  │  ├─ Program.cs                    # AddFastEndpoints + UseFastEndpoints
│  │  └─ Features/Health/GetHealth.cs  # GET /health -> 200 {status,timestamp}
│  ├─ Workbench.Contracts/             # net10 classlib (empty, for API contracts)
│  ├─ Workbench.Infrastructure/        # net10 classlib (empty, for Azure SDK later)
│  └─ Workbench.Client/                # React 19 + TS + Vite + Bootstrap 5
│     └─ src/
│        ├─ main.tsx                   # BrowserRouter + Bootstrap CSS/icons
│        ├─ App.tsx                    # routes; "/" -> "/rag"
│        ├─ navItems.tsx               # the six nav entries (fixed order)
│        ├─ components/AppLayout.tsx   # sidebar shell (Bootstrap utilities)
│        ├─ components/PagePlaceholder.tsx
│        └─ pages/                     # 6 placeholder pages
```
Project references: `Api → Contracts, Infrastructure`; `Infrastructure → Contracts`.
Not created yet (future slices): `infra/`, `setup/`, `samples/`, `tests/`, `docs/`.

## Verified
- `dotnet build` (solution): 0 errors / 0 warnings.
- Client `tsc -b && vite build`: OK.
- Runtime smoke test: `GET http://localhost:5240/health` → 200 `{"status":"ok",...}`.

## How to run locally (two processes, decoupled)
```powershell
dotnet run --project "src/Workbench.Api/Workbench.Api.csproj" --launch-profile https
```
```powershell
npm --prefix "src/Workbench.Client" run dev
```
Ports: API https 7240 / http 5240; Vite dev server 52327 (proxies `/health`, `/api`).

## Gotchas
- Machine SDK is **.NET 11**, but projects target **net10.0**.
- **No `@mui/*` / `@emotion/*`** anymore — any such reference is stale.
- Only Bootstrap **CSS** is imported; when a slice needs JS widgets (modal, dropdown),
  add `import 'bootstrap/dist/js/bootstrap.bundle.min.js'`.
- `DefaultAzureCredential` / Entra only for Azure — never keys/secrets (ADR 007).

## Next slice (do NOT start without Jamal's explicit go)
**Step 2 — Infrastructure / bootstrap:** Bicep for resources + RBAC, shared
`DefaultAzureCredential` registration, setup/readiness skeleton, verify deployment
and identity access. One slice at a time; design with Jamal before coding.
