---
name: add-market-data-provider
description: Add a new market-data provider behind IMarketDataProvider (for example the TASE Data Hub API replacing the stub, or another US source). Use when adding or replacing a price/volume/profile data source. Covers the provider class, options and user-secrets, rate limiting, caching, tests and DI registration.
---

# Add a market-data provider

Providers implement `IMarketDataProvider` and are chosen per `Market`. Read `.claude/rules/market-data.md` first — limits, hours and agorot rules live there.

## Steps
1. **Check the provider's docs** for current rate limits, delay, endpoints and units. Update the table in `market-data.md` with what you found.
2. **Options** — `Options/<Name>Options.cs` bound from section `<Name>` (`ApiKey`, `BaseUrl`, `MaxCallsPerMinute`). Add empty placeholders to `appsettings.json`. The key goes in user-secrets:
   `dotnet user-secrets set "<Name>:ApiKey" "<key>" --project backend/StockDesk.Api`. Never put a real key in any file.
3. **Provider** — `Providers/<Name>MarketDataProvider.cs` implementing `IMarketDataProvider`:
   - `Market Market { get; }`, `Task<Quote> GetQuoteAsync(Symbol, CancellationToken)`, plus profile/volume methods the interface defines.
   - Typed `HttpClient` through `IHttpClientFactory`, timeout, resilience handler, `async` everywhere.
   - Rate limiter honoring `MaxCallsPerMinute`; never exceed it, never loop on 429.
   - Normalize at the boundary: currency set, **agorot → ILS ÷100 for TASE**, timestamps to UTC `DateTimeOffset`, `AsOf` from the provider's timestamp, `IsStub` true only for stubs.
   - Map provider errors to the project's error shape; never put the key in a URL that gets logged.
4. **DI** — register the typed client and provider in `ServiceCollectionExtensions`; the provider registry resolves by `Market`. If it replaces a stub, remove the stub registration, keep the stub class for tests.
5. **Caching** — follow the TTLs in `market-data.md`; screens never trigger a provider call.
6. **Tests** — `StockDesk.Tests/Providers/`: fake `HttpMessageHandler` with recorded JSON; field mapping; agorot conversion; 429/timeout → stale quote kept; rate limiter blocks over-budget calls. No live network in tests.
7. **Docs** — update `market-data.md` (limits, caching), `.doc/architecture.md` (external dependencies), and move the item from "Deferred" to "DONE" in `.plan/000-backlog.md` if it was there.

Run `dotnet test backend` before reporting done.
