# Market Data

How prices, hours and currencies must be handled. Verify provider limits against their current docs before relying on the numbers below, and update this file when they differ.

## Providers, limits and caching
| Provider | Market | Limits | Caching |
|---|---|---|---|
| Finnhub | US | Free tier is about 60 calls/min. Configure `Finnhub:MaxCallsPerMinute` (default 50) and enforce it with a rate limiter in the provider. | Quote: in-memory, TTL = poll interval. Company profile (sector, country): persisted, refresh weekly. |
| TASE stub (`TaseStubMarketDataProvider`) | TASE | None; no network. Returns deterministic fake quotes. | None. Replaced later by the TASE Data Hub API (new provider, same interface). |

- Verified 2026-12-16 from secondary sources only (the official Finnhub and TASE pages were not reachable): Finnhub free tier reported as 60 calls/min (one source says 50, hence the default 50); a 429 means the limit was hit. Check the official pages when you create the key.
- Finnhub `/quote` returns `c` (price), `pc` (previous close), `t` (UNIX time), no volume. The key is sent in the `X-Finnhub-Token` header, never in the URL. Unknown symbols come back as all zeros and are treated as "no price".
- A 429 is never retried: the poller stops the cycle for that market and tries again next cycle.
- The TASE stub drifts its fake price every 5 seconds around a per-symbol base, so live updates are visible. Its schedule is real (below); `MarketData:IgnoreMarketHours` (e2e only) makes it poll anyway.
- The UI and rules read cached/stored quotes; **a screen request never triggers a provider call**.
- The poller walks symbols round-robin within the rate budget. If the budget is short, older quotes stay with their old `AsOf`; never invent a price.
- On provider failure: keep the last quote, mark it stale, log once per cycle, retry next cycle.
- Poll interval is configurable: `MarketData:PollIntervalSeconds` (default 60).
- Stub data is flagged (`IsStub`) and shown as demo in the UI. Prices may be delayed up to 15 minutes; always show `AsOf`.
- 20-day average volume: needs daily volume history. Check what the Finnhub free tier offers; if unavailable, build it from our own stored daily snapshots. Compute once per day, not per poll.

## Exchanges, hours and holidays — separate per market
- Each market has its own calendar in `MarketCalendarService`: trading days, open/close, holidays, early closes. Never share one schedule.
- TASE: since 5 Jan 2026 it trades Monday-Friday. Per press reports Mon-Thu close about 17:35 and Friday about 14:00; other sources list 17:14 and 13:34, so confirm on the official TASE calendar. Configured in `MarketCalendar:Markets:Tase` (`Close`, `DayCloses`); TASE holidays are not filled in yet. Israel time (`Israel Standard Time`). Trading days and hours have changed in recent years — read them from config / the TASE calendar, do not hardcode, and verify the current schedule.
- US: New York time (`Eastern Standard Time`), regular session 09:30–16:00, NYSE/Nasdaq holidays.
- Always use IANA/Windows time zones through `TimeZoneInfo`, never fixed UTC offsets: Israel and New York switch daylight saving on different dates, so the gap between them is not constant.
- Poll a market only while it is open, plus one poll after close to capture the closing price. Outside hours the UI shows the last close.
- "Daily % change" is relative to the previous close of that market.

## Currency and units
- **TASE prices are quoted in agorot** (1/100 ILS). Convert to ILS (÷100) once, at the provider boundary, and set `Currency = ILS`. Nothing past the provider ever sees agorot.
- US prices are USD.
- Portfolio totals mix ILS and USD. MVP uses a single manually configured rate `Fx:UsdIls` (shown in the UI with its value). Live rates and a display-currency toggle are in the deferred list of `.plan/000-backlog.md` (ILS/USD conversion). Never hardcode a rate.
- Keep native currency on every quote and position; convert only when aggregating.
