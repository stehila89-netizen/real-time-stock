# Plan 003 — Market prices, polling and portfolio values

Status: done
Owner: Tehila
Last updated: 2026-12-16
Backlog task: `Market prices: quotes from Finnhub (US) and a TASE stub, background polling, market hours, and portfolio value, daily P&L and exposure | stack:full` (`.plan/000-backlog.md`)
Builds on: `001-2026-12-16-initial-app-setup.md` (done), `002-2026-12-16-csv-import.md` (done)

## Goal
Give every imported position a current price, so the portfolio screen shows real numbers: value per position, total value, daily P&L and exposure by stock, sector, country and currency. Prices arrive in the background and reach the open browser over SignalR.

"Working" means: with demo data imported, the portfolio screen shows a price, value and daily change per position (labeled as demo for TASE stub quotes), totals in ILS using the manual FX rate (shown on screen), exposure tables that add up to 100%, and a price that changes on screen without reload.

## Scope
In scope:
- **Backend**
  - `IMarketDataProvider`, `FinnhubMarketDataProvider` (US, typed `HttpClient`, rate limiter, resilience) and `TaseStubMarketDataProvider` (deterministic fake, `IsStub`, agorot→ILS conversion at the provider boundary).
  - `Quote` entity (symbol, market, price, previous close, currency, `AsOf`, `IsStub`, `IsStale`), repository, migration.
  - `MarketCalendarService`: separate TASE and US calendars (time zones via `TimeZoneInfo`, hours and holidays from configuration).
  - `PricePollingService : BackgroundService`: every `MarketData:PollIntervalSeconds`, polls only open markets (plus one poll after close), round-robin within the rate budget, keeps the last quote and marks it stale on failure.
  - `PortfolioService` computes value, daily P&L and exposure from stored quotes (never calls a provider) with `Fx:UsdIls`.
  - SignalR `QuoteUpdated` event; `GET /api/quote`.
- **Frontend**
  - Portfolio screen: price, daily %, value columns/fields; totals; exposure panels filled; `AsOf` age and demo label; FX rate shown; live refresh on `QuoteUpdated`.
  - Models `quote.model.ts`, extended `portfolio.model.ts` / `position.model.ts`.
- Docs: `.doc/architecture.md`, `.claude/rules/market-data.md` (verified provider limits), `.doc/glossary.md`, `AGENTS.md` (how to set the key).

Out of scope (later backlog items):
- Watchlist screen and 20-day volume average, rules and violations, trade journal.
- Company profile fetching for sector/country (sector and country stay from the import).
- Live FX rates and display-currency toggle (deferred item 10).
- The real TASE Data Hub provider.
- Everything in the "Deferred" section of `.plan/000-backlog.md`.

## Assumptions
- The Finnhub free tier is about 60 calls/min; we configure `Finnhub:MaxCallsPerMinute` (default 50). Limits are verified against current Finnhub docs during the build and `market-data.md` is updated if they differ.
- The API key lives only in `dotnet user-secrets` (`Finnhub:ApiKey`). Without a key the US provider reports "not configured", the app still runs, and US positions show "אין מחיר".
- A screen request never triggers a provider call; the UI reads stored quotes.
- TASE quotes come from the stub (fake, flagged demo) until a real provider exists.
- Quotes keep native currency; conversion happens only when aggregating, with `Fx:UsdIls` (0 means not set: totals show per currency and a notice).
- Positions without a quote are listed with no value and excluded from totals; the screen says how many are missing a price.
- Tests never call the network; the Finnhub client is tested with a fake `HttpMessageHandler`.
- E2E runs with the stub only (no key) on `StockDesk_E2E`.
- No commit or push without explicit approval.

## Open Questions
Answer inline by replacing the "Answer:" line. The recommendation is used if left blank.

1. **Finnhub key.** Do you have (or will you create) a free Finnhub key? Recommended: **build and test everything without it**; you add the key later with `dotnet user-secrets set "Finnhub:ApiKey" "<key>"`, and I do one live check once you tell me it is set.
   Answer: (blank) — recommendation applied.
2. **Stub for US too when there is no key?** Recommended: **no.** US positions without a key show "אין מחיר" rather than fake numbers, so demo data is never mistaken for real US prices.
   Answer: (blank) — recommendation applied.
3. **FX rate.** Recommended: **you enter the number once in configuration** (placeholder `0` in `appsettings.json`, your value in user-secrets as `Fx:UsdIls`); until it is set, totals show per currency and the screen says the rate is missing.
   Answer: (blank) — recommendation applied.
4. **One plan or two?** The backlog item bundles quotes with portfolio math. Recommended: **keep one plan**, because the quote work has nothing visible without the math. Say "split" to get plan 003 (quotes + polling) and 004 (portfolio values).
   Answer: (blank) — recommendation applied.
5. **TASE trading hours.** Recommended: **configurable in `appsettings.json`** with the current schedule verified against the official TASE calendar during the build; holidays listed in config for 2026–2027.
   Answer: (blank) — recommendation applied.

## Steps
1. Read `.claude/rules/market-data.md`, the `add-market-data-provider` skill and `.doc/architecture.md`; verify Finnhub limits and endpoints and the current TASE schedule against official docs; update the rule file if they differ.
2. Models and migration: `Quote`; repository `IQuoteRepository`; apply to LocalDB.
3. `IMarketDataProvider` + `TaseStubMarketDataProvider` (agorot ÷100 at the boundary) + `FinnhubMarketDataProvider` with options, rate limiter and resilience; DI registration.
4. `MarketCalendarService` with per-market hours/holidays from config; unit tests across DST changes.
5. `PricePollingService`: interval, open-market gating, post-close poll, round-robin budget, stale marking, one log line per failed cycle; SignalR `QuoteUpdated`.
6. `PortfolioService`: value, daily P&L, exposure (stock, sector, country, currency), FX handling; `GET /api/quote`; extend DTOs and `.orchestrate/api-contract.yaml`.
7. Frontend: models, API methods, portfolio screen fields, totals, exposure panels, `AsOf` age and demo label, FX display, `QuoteUpdated` handling; Hebrew texts with no recommendation wording.
8. Tests: backend unit (calendar, provider mapping, polling with fake clock/provider, portfolio math from a fixed fixture), frontend unit, e2e at 360 and 1280 px with the stub.
9. Docs: architecture, glossary, `market-data.md`, `AGENTS.md`.
10. Run the full verification set (build, test, typecheck, lint, e2e on the E2E database) and report in Hebrew.

## Validation
- V1: totals, daily P&L and each exposure table match hand-computed values from a fixed fixture (`dotnet test`).
- V2: exposure percentages in each table sum to 100% (±0.01) (`dotnet test`).
- V3: a TASE price of 4835 agorot becomes 48.35 ILS at the provider boundary; nothing downstream sees agorot (`dotnet test`).
- V4: the polling service polls only markets open at a fixed fake time, polls once after close, and respects the call budget (`dotnet test`).
- V5: a provider failure keeps the last quote, marks it stale, and logs once per cycle (`dotnet test`).
- V6: the TASE and US calendars give correct open/close across the different DST switch dates of Israel and New York (`dotnet test`).
- V7: a screen request (`GET /api/portfolio`, `GET /api/quote`) makes zero provider calls (`dotnet test`).
- V8: stub quotes are flagged and the UI shows a demo label and the `AsOf` age (frontend unit + e2e).
- V9: a new quote reaches an open portfolio screen without reload (e2e).
- V10: with `Fx:UsdIls` unset, totals show per currency and a missing-rate notice (frontend unit).
- V11: no key appears in any file, log or response; `Finnhub:ApiKey` in `appsettings.json` is empty (`npm test` at the repo root).
- V12: `dotnet build backend`, `dotnet test backend`, `npm run typecheck`, `npm run lint`, `npm run build`, `npm test`, `npm run test:e2e` all pass.
- V13: screens work at 360 px with no horizontal overflow and `dir="rtl"` (e2e).
- V14: UI text contains no recommendation wording (conventions test).

## Build notes
- Finnhub limits and the TASE schedule could only be checked against secondary sources (official pages were not reachable). TASE closing times conflict between sources (Mon-Thu 17:35 vs 17:14; Friday 14:00 vs 13:34), so they are config values to confirm. TASE holidays are not filled in.
- Found while testing: the config binder silently ignores dictionaries keyed by date, so early closes are a list.
- `MarketData:IgnoreMarketHours` was added so the e2e suite can see live stub updates at any time of day.

## Risks
- **Finnhub free-tier limits or data differ from the docs.** Mitigation: verify first (Step 1), keep the limit configurable, never invent a price.
- **Wrong TASE schedule.** Mitigation: config-driven, verified against the official calendar, tested.
- **Daylight-saving gaps between Israel and New York.** Mitigation: `TimeZoneInfo` only, calendar tests across both switch dates.
- **Delayed or stale data mistaken for live.** Mitigation: `AsOf` age and stale/demo labels on every price.
- **Background service flakiness in tests.** Mitigation: injectable `TimeProvider` and fake provider; no real timers in tests.
- **Key leakage.** Mitigation: user-secrets only, redaction, secret scan test.

## Rollout Order
1. Models, migration, provider interface, stub.
2. Calendar and polling service.
3. Finnhub provider.
4. Portfolio math and DTOs.
5. Frontend, then e2e.
6. Docs and full verification.

## Rollback
Revert the commits of this plan. The `Quote` table can be dropped by reverting its migration (`dotnet ef database update <PreviousMigration>`), which affects no imported positions or trades.
