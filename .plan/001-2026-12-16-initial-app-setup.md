# Plan 001 — Setup an initial working app

Status: active
Owner: Tehila
Last updated: 2026-12-16
Backlog task: `Setup an initial working app | stack:full` (`.plan/000-backlog.md`)

## Goal
Create the empty-but-working skeleton of StockDesk: an Angular app and an ASP.NET Core API that run side by side on localhost, are wired end to end (REST and SignalR), follow every rule in `.claude/rules/`, and have working test, lint and build commands. No product feature is built here; this plan only makes the ground ready for them.

"Working" means: start both apps, open the browser, see a Hebrew RTL shell with navigation, and see that the page really talked to the API and the database.

## Scope
In scope:
- `frontend/`: Angular (latest, standalone) + Angular Material + Tailwind CSS v4, Hebrew RTL shell, navigation to five placeholder screens (portfolio, watch, rule, trade, import), shared SignalR connection service, API client service, one shared page-header component (title + actions area, used by every screen).
- `backend/`: solution `StockDesk.sln`, projects `StockDesk.Api` and `StockDesk.Tests`; layer folders (Controllers, Services, Repositories, Models, Dtos, Providers, Parsers, Hubs); EF Core on SQL Server LocalDB with an initial migration; `LiveHub` at `/hub/live`; CORS for `http://localhost:4200`; standard error shape; options classes with empty placeholders; user-secrets initialized.
- One thin vertical slice proving the wiring: `GET /api/portfolio` returns an empty portfolio summary through Controller → Service → Repository → DB; the portfolio screen renders it; the shell shows a live "connected" indicator from SignalR.
- Tooling: `typecheck`, `lint`, `test`, `test:e2e` scripts (frontend); `dotnet build` / `dotnet test` (backend); one Playwright smoke test; root-level `package.json` only if needed to run the existing `tests/hooks` suite.
- Docs updated in the same change (`AGENTS.md` commands, `.doc/architecture.md`).

Out of scope (belongs to later plans, none of it is started here):
- Any real feature: import, positions, quotes, polling, rules, journal, watchlist logic.
- `IMarketDataProvider`, Finnhub, TASE stub, `IBrokerImportParser` implementations.
- Everything in the "Deferred" section of `.plan/000-backlog.md`.
- Authentication, Docker, deployment.

## Assumptions
- The machine has the latest .NET LTS SDK, Node.js LTS, npm, and SQL Server LocalDB; the `dotnet-ef` tool can be installed. Step 1 verifies this and stops if not.
- Tailwind v4 works alongside Angular Material via `@tailwindcss/postcss` and a `.postcssrc.json`; Material uses its prebuilt theme with `--mat-sys-*` tokens overridden in `:root` (per `.claude/rules/angular.md`, no new theme stylesheet).
- Frontend writes `.orchestrate/api-contract.yaml` first, then the backend implements exactly it (dev-loop order in the agent files).
- Ports: API `http://localhost:5080`, frontend `http://localhost:4200`.
- Component `.scss` files stay empty; styling is Tailwind utilities in `.html`.
- Single user, no auth, nothing is committed or pushed by this plan without explicit approval.

## Open Questions
Answer inline by replacing the "Answer:" line. The recommendation is used if left blank.

1. **Test runner for Angular unit tests.** Newer Angular defaults to Vitest.
   Recommended: use the CLI default (Vitest) — matches `writing-tests` skill.
   Answer:
2. **Linting.** Recommended: `angular-eslint` + Prettier with `semi: false` to enforce `code-style.md`.
   Answer:
3. **Icon package.** `ui-and-styling.md` names `lucide-react`, which is React-only. Recommended: use `lucide-angular` and keep one icon name per concept; update the rule's wording to "lucide icons".
   Answer:
4. **Toasts.** `sonner` is React-only. Recommended: use `ngx-sonner` (Angular port of the same library) so the rule stays valid.
   Answer:
5. **Root `package.json`.** The hook tests in `tests/` run with plain `node --test`. Recommended: add a minimal root `package.json` (`"type": "module"`, `"test": "node --test tests"`) so `npm test` at the repo root works, as `writing-tests` says.
   Answer:
6. **Where do the API tests live.** Recommended: `backend/StockDesk.Tests/` with `WebApplicationFactory` and an in-memory/test database for integration tests.
   Answer:

## Steps
Work in this order; each step ends with its check passing before the next begins.

1. **Verify tooling.** `dotnet --version`, `node --version`, `npm --version`, LocalDB (`sqllocaldb info`). Install `dotnet-ef` as a local tool (`dotnet new tool-manifest`, `dotnet tool install dotnet-ef`) so the version is pinned in the repo. Stop and report if anything is missing.
2. **API contract.** Frontend agent writes `.orchestrate/api-contract.yaml` for: `GET /api/portfolio` (empty summary: totals per currency, exposure lists, `asOf`), `GET /api/health`, SignalR hub `/hub/live` with the `PortfolioChanged` event. Singular routes per `naming.md`.
3. **Backend skeleton** (`backend/`):
   - `dotnet new sln -n StockDesk`; `dotnet new webapi` as `StockDesk.Api`; `dotnet new xunit` as `StockDesk.Tests`; add references; enable nullable.
   - Create the layer folders and the minimal slice: `PortfolioController`, `IPortfolioService`/`PortfolioService`, `IPositionRepository`/`PositionRepository`, `Position` model, `PortfolioDto`.
   - `StockDeskDbContext` with `PositionConfiguration`; connection string to `(localdb)\MSSQLLocalDB`, database `StockDesk`, Windows auth (no password anywhere).
   - First migration `AddPosition`; `dotnet ef database update`.
   - `Program.cs`: DI via `ServiceCollectionExtensions`, CORS for `http://localhost:4200` only, Kestrel on `localhost:5080`, SignalR `LiveHub` mapped at `/hub/live`, standard error handling middleware per the `error-handling` skill, `GET /api/health`.
   - Options classes (`MarketDataOptions`, `FinnhubOptions`, `FxOptions`) with empty placeholders in `appsettings.json`; `dotnet user-secrets init`. Nothing reads a real key yet.
4. **Backend tests.** Unit test for `PortfolioService` with a fake repository; integration tests with `WebApplicationFactory` for `GET /api/portfolio` (200, shape) and `GET /api/health`; unknown route → standard 404 error shape.
5. **Frontend skeleton** (`frontend/`):
   - `ng new` with standalone, SCSS, routing, strict mode, no SSR; set `<html lang="he" dir="rtl">`.
   - Add Angular Material (prebuilt theme), Tailwind v4 + `@tailwindcss/postcss` with `.postcssrc.json`, single `src/globals.css` with `:root` tokens and `@theme inline`.
   - Remove generated inline-style leftovers; every component has `.ts`, `.html`, `.scss`.
   - Layout: app shell with side navigation (becomes a top/drawer on mobile), `PageHeaderComponent` (title + actions slot, "add" actions at the top).
   - `src/app/models/portfolio.model.ts` mirroring `PortfolioDto`; `core/api.service.ts`; `core/live.service.ts` (single SignalR connection, connection state as a signal).
   - Five routed placeholder screens under `features/` (`portfolio`, `watch`, `rule`, `trade`, `import`) with Hebrew titles and an empty state; the portfolio screen calls `GET /api/portfolio` and shows the (empty) summary and loading/error states.
   - Shell shows "מחובר / לא מחובר" from `LiveService`.
6. **Frontend tests.** Unit: `PageHeaderComponent`, `LiveService` state, portfolio screen with a mocked API (loading, empty, error). E2E (Playwright): app loads at 360 px and 1280 px, `dir="rtl"`, navigation reaches all five screens, portfolio screen shows the empty state.
7. **Scripts and lint.** Define `start`, `build`, `test`, `test:e2e`, `typecheck` (`tsc --noEmit -p tsconfig.app.json`), `lint`; Prettier `semi: false`. Add the root `package.json` if approved (Open Question 5).
8. **Docs and rules.** Update `AGENTS.md` commands to the real ones, `.doc/architecture.md` (folder layout, ports, change log), `ui-and-styling.md` icon/toast wording if Questions 3–4 are approved. Add any new term to `.doc/glossary.md` first.
9. **Reports.** Frontend and backend agents write their reports to `.orchestrate/`; QA verifies against Validation below.

## Validation
Each item is provable by a command or test.
- V1 `dotnet build backend` succeeds with no new warnings.
- V2 `dotnet test backend` passes, including: service unit test, `GET /api/portfolio` 200 with the DTO shape, `GET /api/health` 200, unknown route returns the standard error shape.
- V3 `dotnet ef migrations list --project backend/StockDesk.Api` shows `AddPosition` applied, and `dotnet ef database update` is a no-op afterward.
- V4 `cd frontend && npm run typecheck`, `npm run lint`, `npm run build` all pass.
- V5 `cd frontend && npm test` passes; `npm run test:e2e` passes at 360 px and 1280 px widths.
- V6 E2E asserts `html[dir="rtl"][lang="he"]`, all five navigation targets render, and the portfolio screen shows the empty state with data from the real API.
- V7 A script/test confirms every `*.component.ts` has sibling `.html` and `.scss` files and contains no inline `template:` or `styles:`.
- V8 A grep check confirms no `ml-`, `mr-`, `left-`, `right-`, `text-left` utilities and no `style="` attributes in `frontend/src`.
- V9 No semicolons at line end in `frontend/src/**/*.ts` (lint rule or script).
- V10 `node --test tests/hooks` still passes (119+ tests).
- V11 `git ls-files` plus a content scan shows no API key, password or `.env` file in the repo; `appsettings.json` has only empty placeholders.
- V12 Starting `dotnet run --project backend/StockDesk.Api` and `npm start` shows the shell "מחובר" indicator within 5 seconds; CORS rejects another origin (test).
- V13 No endpoint, type or method is named like an order action (`PlaceOrder`, `SubmitOrder`, `Buy`, `Sell`).

## Risks
- **Tailwind v4 + Angular Material coexistence** (style resets, specificity). Mitigation: Material prebuilt theme, token overrides only, verify in step 5 before building screens; fall back to using Material only for components and Tailwind for layout.
- **React-only libraries named in `ui-and-styling.md`** (`lucide-react`, `sonner`). Mitigation: Open Questions 3–4; rule wording updated only after approval.
- **Component `.scss` vs "no new CSS files" rule.** Mitigation: files stay empty; documented in `angular.md`.
- **LocalDB missing or different instance name.** Mitigation: step 1 check; connection string in config, not code.
- **Hooks are off locally** (`disableAllHooks: true`), so no automatic guard against secrets or commits. Mitigation: V10, V11 checked manually by QA; consider enabling hooks before the loop runs.
- **Generator output noise** (`ng new`, `dotnet new` boilerplate). Mitigation: delete sample controllers/components; keep the diff to what the plan lists.
- **Scope creep into features.** Mitigation: the Scope list is the limit; anything else becomes a new backlog item.

## Rollout Order
1. Step 1–2 (tooling, contract) →
2. Steps 3–4 (backend + tests) →
3. Steps 5–7 (frontend + tests + scripts) →
4. Step 8 (docs) →
5. QA against Validation; optional security review →
6. Human reviews the working tree. **No commit and no push without explicit approval** (`git-workflow.md`); the user decides when to commit and how to split it (suggested: backend, frontend, docs/tooling as three commits).

## Rollback
Nothing here touches production or shared state. To undo: `git clean`/delete `frontend/` and `backend/` (they are new, untracked directories) and drop the local database with `dotnet ef database drop --project backend/StockDesk.Api` (LocalDB only). Doc and rule edits are reverted with `git checkout -- <file>` once committed, or by hand before the first commit. Because no commit or push happens without approval, rollback before approval is deletion of the new directories.
