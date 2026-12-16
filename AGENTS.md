# StockDesk

A personal, local-only stock-tracking control center for one user who trades on the Tel Aviv
Stock Exchange (TASE) and US markets through two brokers: Meitav Trade and Colmex Pro.
It is **read-only**: it imports broker exports and market data, shows one unified portfolio,
and checks the user's own rules. It never trades.

## Stack and layout
- `frontend/` — Angular (latest, standalone) + TypeScript, Angular Material, Tailwind CSS v4. Hebrew, RTL.
- `backend/` — ASP.NET Core Web API on the latest .NET LTS (C#), EF Core, SignalR.
  - `backend/StockDesk.Api/` — Controllers, Services, Repositories, Models, Dtos, Providers, Parsers, Hubs
  - `backend/StockDesk.Tests/` — xUnit tests and anonymized sample files
- Database: SQL Server LocalDB, reached only through repository interfaces.
- `.doc/` — product definition, architecture, glossary. `.plan/` — plans; `.plan/000-backlog.md` is the only backlog.
- `.claude/` — rules, skills, agents, hooks.

## Commands
Run `dotnet tool restore` once (pins `dotnet-ef`). Unit specs sit beside their source as `*.spec.ts`; e2e tests are in `frontend/tests/e2e/`. `npm test` at the repo root runs the hook and convention tests.
```bash
# backend (from repo root)
dotnet run --project backend/StockDesk.Api     # API on http://localhost:5080
dotnet build backend
dotnet test backend
dotnet tool restore
dotnet ef migrations add <Name> --project backend/StockDesk.Api
dotnet ef database update --project backend/StockDesk.Api
dotnet user-secrets set "Finnhub:ApiKey" "<key>" --project backend/StockDesk.Api
dotnet user-secrets set "Fx:UsdIls" "3.6" --project backend/StockDesk.Api   # manual USD/ILS rate for totals
dotnet user-secrets set "Anthropic:ApiKey" "<key>" --project backend/StockDesk.Api   # Hebrew sentence -> rule translation; model name is config `Anthropic:Model`

# frontend
cd frontend && npm start          # http://localhost:4200
cd frontend && npm run build
cd frontend && npm test           # unit
cd frontend && npm run test:e2e   # Playwright; stop the dev API first (e2e starts its own on :5080 with DB StockDesk_E2E)
cd frontend && npm run typecheck
cd frontend && npm run lint
npm test                          # repo root: hooks + conventions
```

## Troubleshooting
- Browser shows `ERR_EMPTY_RESPONSE` / `ERR_CONNECTION_RESET` and `npm start` exited with code 134 ("Zone Allocation failed"): the Angular dev-server cache in `frontend/.angular/cache` is corrupt. Run `cd frontend && npx ng cache clean`, then `npm start`.

## Hard rules
- **Read-only.** Never place, modify or cancel buy/sell orders. No code path may call a broker's trading API.
- **Never store broker passwords** or session tokens — not in code, DB, logs or files.
- **No investment recommendations** in UI text. Show data, estimates and the user's own rules only.
- API keys live in `dotnet user-secrets` only, never in code or committed config.
- Single user, no auth, localhost only.

Details: `.claude/rules/safety.md`.

## Backlog scope
Only the "Current queue" in `.plan/000-backlog.md` is work to do. Its "Deferred" section is out of MVP scope: never plan, ticket or build a deferred item unless the user names it explicitly. Do not continue from the queue into the deferred list.

## Keeping this up to date
When you discover a convention or make an architecture decision, update the relevant file in
the same change: a rule in `.claude/rules/`, a decision in `.doc/architecture.md`, a term in
`.doc/glossary.md`.

## Always-on rules
@.claude/rules/safety.md
@.claude/rules/code-style.md
@.claude/rules/naming.md
@.claude/rules/ui-and-styling.md
@.claude/rules/git-workflow.md
@.claude/rules/market-data.md

Scoped rules load by path: `.claude/rules/angular.md` (frontend/), `.claude/rules/dotnet.md` (backend/).
