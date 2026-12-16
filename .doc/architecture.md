# System Architecture

## Purpose
- Provide a concise architecture reference for service boundaries, ownership, and major flows.

## System Overview
A local single-user system. An Angular app talks to an ASP.NET Core API over REST and SignalR. The API stores data in SQL Server LocalDB, imports broker files, polls market-data providers in the background, and evaluates the user's rules. Nothing is exposed beyond localhost, and nothing can trade.

```
Angular (localhost:4200) ── REST + SignalR ──> ASP.NET Core API (localhost:5080)
                                                 ├─ Controllers → Services → Repositories → SQL Server LocalDB
                                                 ├─ PricePollingService (BackgroundService)
                                                 │     ├─ IMarketDataProvider: Finnhub (US), TASE stub
                                                 │     └─ RuleEvaluationService → LiveHub (SignalR)
                                                 └─ ImportService → IBrokerImportParser (one per broker format)
```

## Frontend Constraints
- Angular latest, standalone, OnPush, signals; Angular Material; Tailwind CSS v4 with tokens in `globals.css`.
- Three files per component (`.ts`, `.html`, `.scss`); models in `models/*.model.ts`.
- Hebrew, RTL, mobile-first. Details: `.claude/rules/angular.md`, `.claude/rules/ui-and-styling.md`.
- Screens: Dashboard (portfolio), Watchlist, Rules, Trade journal, Import. One shared SignalR connection service.

## Primary Components
| Component | Responsibility |
|---|---|
| `PortfolioService` | Combine positions and latest quotes into totals, daily P&L, exposure by stock/sector/country/currency. |
| `PositionService`, `WatchService`, `TradeService`, `RuleService` | CRUD and queries for their entity, via repositories. |
| `ImportService` | Select a parser, run it, replace a broker's positions in one transaction, upsert trades by `ExternalId`. |
| `IBrokerImportParser` | One implementation per format: `GenericCsv` now, `Meitav` and `Colmex` once real samples exist. |
| `PricePollingService` | `BackgroundService`; every `MarketData:PollIntervalSeconds` (default 60) polls open markets, stores quotes, triggers rule evaluation, pushes SignalR events. |
| `IMarketDataProvider` | `FinnhubMarketDataProvider` (US), `TaseStubMarketDataProvider` (fake, flagged `IsStub`). Later: TASE Data Hub API. |
| `MarketCalendarService` | Per-market hours, holidays and time zones. |
| `RuleEvaluationService` + `IRuleEvaluator` | One evaluator per rule type; produces `Violation`s from a portfolio snapshot. |
| `LiveHub` (`/hub/live`) | SignalR events: `QuoteUpdated`, `ViolationRaised`, `ViolationCleared`, `PortfolioChanged`. |

## Data Flow
1. **Import**: browser uploads file → `POST /api/import` → parser → positions (broker snapshot) and trades → `PortfolioChanged`.
2. **Poll**: timer → open markets → provider quotes (rate-limited, cached) → store → evaluate rules → `QuoteUpdated` / `ViolationRaised`.
3. **View**: screens read stored quotes and positions through the API; they never call providers.
4. **Journal**: user creates a trade manually or links an imported trade, adding entry/exit reason.

## Auth
None. Single user, localhost only. Kestrel binds to `localhost`; CORS allows `http://localhost:4200` only. No credentials of any kind are stored.

## External Dependencies
- Finnhub (US quotes, profiles) — key in user-secrets `Finnhub:ApiKey`.
- TASE: stub now; TASE Data Hub API later.
- Anthropic API (natural-language rules, plan 004) — official `Anthropic` NuGet package, key in user-secrets `Anthropic:ApiKey`, model in `Anthropic:Model`. Receives only the user's sentence (and sector/country names). Used through `IRuleParserService`.
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, database `StockDesk`, Windows auth).

## Operational Concerns
- Logging: structured, no keys, no file contents, no portfolio values above Debug.
- Resilience: provider calls have timeout, retry and a rate limiter; on failure the last quote stays and is marked stale.
- Errors: standard shape per the `error-handling` skill.
- Config: `MarketData:PollIntervalSeconds`, `Finnhub:MaxCallsPerMinute`, `Fx:UsdIls`, volume-ratio threshold.

## Decisions
- **Layers in one API project** (`StockDesk.Api`) plus `StockDesk.Tests`; split into projects only if a boundary starts to hurt.
- **Entities never leave the API**; controllers return DTOs mirrored in `frontend/src/app/models/`.
- **Generic CSV format** (UTF-8, header row, `.` decimal, ISO dates):
  - positions: `broker,symbol,market,quantity,avg_buy_price,currency,sector,country`
  - trades: `broker,symbol,market,side,quantity,price,currency,executed_at,external_id`
  - sample files: `backend/StockDesk.Tests/Samples/`
- **Import semantics**: positions are a per-broker snapshot (only brokers present in the file are replaced); trades are idempotent by `(Broker, ExternalId)`.
- **Import is all-or-nothing**: any invalid row means HTTP 422 with every error and its line, and nothing is written. Duplicate rows are errors. Tase pairs with Ils, Us with Usd. Dates need an offset. Prices are in main units (never agorot). Limits: 5 MB, 10,000 rows; uploads are held in memory, never written to disk. Own strict CSV reader (`CsvRecordReader`), no third-party CSV library.
- **E2E isolation**: Playwright starts the API with `ASPNETCORE_ENVIRONMENT=E2E`, which uses database `StockDesk_E2E` (recreated at startup; refuses any DB name not ending in `_E2E`). The e2e global setup aborts unless `/api/health` reports `E2E`, so the dev API on port 5080 must be stopped before `npm run test:e2e`.
- **Sector and country**: from the provider profile where available (US); editable by the user on the stock; TASE stays manual until a real provider exists.
- **FX in the MVP**: ILS/USD live conversion is out of scope (deferred in `.plan/000-backlog.md`), but totals and percentages need one common currency. The MVP uses one manually set rate `Fx:UsdIls`, always shown in the UI. *Confirmed by the user (2026-12-16).*
- **Rule types in the MVP**: `MaxPosition`, `MaxGroup`, `Drawdown`, `DailyChange` (add more with the `add-rule-type` skill).
- **Volume average (decided)**: check what the Finnhub free tier offers. If daily volume history is unavailable, build the 20-day average from our own daily snapshots; until 20 days exist the UI shows "אין מספיק נתונים".
- **TASE calendar (decided)**: trading days, hours and holidays are read from configuration, never hardcoded. Verify the current TASE schedule against the official calendar when implementing `MarketCalendarService`.

- **Prices (plan 003)**: `PricePollingService` (BackgroundService) walks the symbols of each open market round-robin within the provider's call budget, upserts `Quote` rows and sends SignalR `QuoteUpdated`. A closed market gets one full pass after its close. A failure keeps the last quote, marks it stale and logs one warning per market per cycle. Screens read stored quotes only. `MarketCalendarService` reads per-market schedules from `MarketCalendar` config (time zone, trading days, per-weekday close, holidays, early closes).
- **Portfolio math**: value = quantity x price; daily P&L = quantity x (price - previous close). Combined ILS figures and exposure need every priced position in ILS or the manual rate `Fx:UsdIls`; without it the API returns per-currency totals and `fxMissing`. Positions without a quote are counted and excluded.
- **Finnhub client**: typed `HttpClient`, resilience handler (one retry on 5xx/network, never on 429), shared sliding-window call budget (`Finnhub:MaxCallsPerMinute`).
- **Rules and violations (plan 005)**: only rules are stored (`Rule` table). A violation is computed: `RuleEvaluationService` evaluates the enabled rules (one `IRuleEvaluator` per type) on a `PortfolioSnapshot`, the same snapshot `PortfolioService` uses, so rule percentages equal the dashboard exposure. A max rule breaks strictly above its limit; drawdown and daily change break at or beyond X. A rule that cannot be checked (no price, no `Fx:UsdIls`, symbol not held, empty group) is reported as not checked with a reason, never as passing. `ViolationNotifier` (singleton) diffs the violation keys after each polling cycle, positions import and rule change, and sends SignalR `ViolationRaised` / `ViolationCleared`. API: `/api/rule` (CRUD, max 100 rules), `GET /api/violation`. Violation texts state facts and the user's own rule, never advice.
- **Natural-language rules (plan 004)**: `POST /api/rule/parse` takes the user's sentence and returns a validated rule preview; it saves nothing (saving is the normal `POST /api/rule`, after the user presses "שמירה"). `ClaudeRuleParserService` builds the request, `IClaudeMessageClient` (`AnthropicMessageClient`, official `Anthropic` NuGet package) sends it, and `RuleParseValidator` checks the answer. The answer is forced into a JSON schema (structured output, `output_config.format`) built from `RuleCatalog`, the one list of rule types that also feeds the system prompt, so a new rule type appears in both automatically. Structured output was chosen over forced tool use because the model family does not allow a forced `tool_choice`. Sent to Anthropic: the fixed system prompt, the sentence inside `<request>` tags, and the portfolio's sector and country names. Never symbols, quantities, prices or keys. Claude's answer is untrusted: exact field set, known type, symbol held in the portfolio, group name from the portfolio, threshold range (same checks as the form). No Claude text reaches the screen: the frontend builds the preview sentence from the validated fields with the same function that words the saved rule. Error codes: `rule_unclear`, `rule_unknown_symbol`, `rule_value_invalid` (422), `parser_unavailable` (503). Model name and timeout are config (`Anthropic:*`); no `temperature` is sent because the current small model rejects non-default values. The `E2E` environment swaps in `E2eClaudeMessageClient`, which answers by keyword, so no browser test touches the network.

## Layout (as built)
- `backend/StockDesk.sln`: `StockDesk.Api` (Controllers, Services, Repositories, Repositories/Configurations, Models, Dtos, Hubs, Options, Infrastructure, Providers/, Parsers/ reserved) and `StockDesk.Tests`.
- `frontend/src/app/`: `core/` (api, live), `shared/` (page-header, empty-state), `models/`, `features/{portfolio,watch,rule,trade,import}`; single global stylesheet `frontend/src/globals.css`.
- Ports: API `http://localhost:5080`, frontend `http://localhost:4200`. Error shape: `{ error: { code, message, details? }, requestId }`. SignalR hub `/hub/live`, event `PortfolioChanged`.
- API contract written for the dev loop: `.orchestrate/api-contract.yaml` (generated, not committed).
- Versions at setup: .NET 10 (LTS), EF Core 10, Angular 22, Angular Material 22, Tailwind 4, Vitest 5, Playwright.

## Change Log
- 2026-12-16 — Natural-language rules built (plan 004): `POST /api/rule/parse`, `ClaudeRuleParserService`, `RuleParseValidator`, `RuleCatalog`, translate card with preview on the rules screen. Needs `Anthropic:ApiKey` in user-secrets for real use.
- 2026-12-16 — Rules built (plan 005): `Rule` entity, four evaluators, shared `PortfolioSnapshot`, `/api/rule`, `GET /api/violation`, SignalR `ViolationRaised`/`ViolationCleared`, rules screen, violations panel and nav badge.
- 2026-12-16 — Market prices built (plan 003): `Quote` entity, `IMarketDataProvider` with Finnhub and the TASE stub, market calendars, polling service, portfolio value / daily P&L / exposure, `GET /api/quote`, SignalR `QuoteUpdated`.
- 2026-12-16 — Generic CSV import built (plan 002): `POST /api/import`, `GET /api/position`, `Trade` entity, positions table on the portfolio screen, import screen, isolated E2E environment.
- 2026-12-16 — Initial app skeleton built (plan 001): empty `GET /api/portfolio` through all layers to LocalDB, SignalR connection, Hebrew RTL shell with five placeholder screens.
- 2026-12-16 — Initial architecture and decisions recorded from the MVP brief.
