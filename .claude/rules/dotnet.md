---
paths:
  - "backend/**"
---

# .NET (backend/)

C# on the latest .NET LTS, ASP.NET Core Web API, nullable reference types on. C# keeps its semicolons — `code-style.md` covers JS/TS only.

## Layers (one direction only)
`Controllers → Services → Repositories → DbContext`
- `Controllers/` — thin: bind, validate, call one service, return a DTO. No business logic, no `DbContext`.
- `Services/` — business logic. **Every service class and interface ends with `Service`** (`PortfolioService`, `IPortfolioService`). This includes the hosted poller: `PricePollingService : BackgroundService`.
- `Repositories/` — the only code that touches EF Core. Each has an interface (`IPositionRepository`); services depend on the interface.
- `Models/` — EF entities and domain types. **Never returned from a controller.**
- `Dtos/` — request/response shapes; suffix `Dto`. Mirror them in `frontend/src/app/models/`.
- `Providers/` (`IMarketDataProvider`), `Parsers/` (`IBrokerImportParser`), `Hubs/` (SignalR) sit beside the layers and are reached through interfaces.

## Rules
- Data, market providers and broker parsers are accessed **only through interfaces**, registered in DI. Swapping SQL Server or a provider must not touch a controller.
- **Async for every external call** (DB, HTTP, file, SignalR): `async Task`, accept and pass `CancellationToken`. No `.Result` / `.Wait()`.
- `HttpClient` only via `IHttpClientFactory` typed clients with timeout and retry (`Microsoft.Extensions.Http.Resilience`).
- Money, prices, quantities are `decimal`, never `double`. Timestamps are `DateTimeOffset` in UTC; convert to exchange time only in `MarketCalendarService`.
- Routes and entity names are singular and follow the glossary: `/api/position`, `/api/rule`.
- Options classes bind from config sections (`Finnhub`, `MarketData`, `Fx`); secrets only from user-secrets.
- Errors follow the `error-handling` skill. Never return exception messages that contain keys or file contents.
- Read-only product: no endpoint or client may place orders (see `safety.md`).

## Persistence and migrations
- SQL Server LocalDB, EF Core. **Migrations are the schema source of truth** (the `database-schema` skill's Postgres/`schema.sql` shape does not apply here).
- Every model change gets a migration: `dotnet ef migrations add <ImperativeName> --project backend/StockDesk.Api`. Commit the migration. Never edit an applied migration; add a new one.
- Configure entities with `IEntityTypeConfiguration<T>`; `decimal(18,4)` for prices, `decimal(18,6)` for quantities.

## Tests
xUnit in `backend/StockDesk.Tests/`. Services tested with fake repositories/providers; parsers with anonymized samples; no live network calls. Follow the `writing-tests` skill.
