# Prioritized Backlog

Format:
- `- [ ] <title>`
- `- [ ] <title> | figma:<url>`   optional design reference
- `- [ ] <title> | stack:full`    opts the task into the backend stage


Current queue:
- [ ] Watchlist: price, daily % change, volume vs. 20-day average | stack:full
- [ ] Trade journal: manual entries with entry and exit reasons, linked to imported trades | stack:full

<!--
RULE FOR EVERY AGENT AND THE DEV LOOP:
Only the "Current queue" above is work to do. The "Deferred" section below is OUT OF MVP SCOPE:
never plan, ticket or build any item from it unless the user names that exact item in their request.
Being listed below is not permission to start. Do not "continue to the next item" into it.
To start a deferred item, the user moves it up into "Current queue".
-->

## Deferred — out of MVP, do NOT start without an explicit user request
Priority order, highest first. Lines are intentionally written as plain text (no checkbox) so the loop cannot pick them up as tasks. To activate one, move it to "Current queue" as `- [ ] <title>`.

1. Daily Hebrew summary: Claude writes a short daily summary in Hebrew for every stock in the portfolio and watchlist | stack:full
2. Phone notifications: push rule violations and key events to the phone | stack:full
3. Maya reports: TASE (Maya) filings per Israeli stock | stack:full
4. Stock page: fundamentals from FMP and multiples vs. sector | stack:full
5. Valuation: DCF with editable assumptions, plus reverse DCF | stack:full
6. Momentum scanner: unusual volume, 52-week-high breakout, trend change | stack:full
7. TASE "smart money" flows: institutional flow data for TASE stocks | stack:full
8. Backtesting: backtest every scanner signal | stack:full
9. Monthly journal stats: win rate, average gain vs. average loss | stack:full
10. ILS/USD conversion: live rate and display-currency choice for portfolio value (the MVP uses one manual rate) | stack:full
11. TradingView link: chart link for every stock
12. Docker and cloud deployment: containerize and deploy beyond localhost | stack:full
13. Direct broker connection, only if a read-only API becomes available | stack:full

## DONE
- [x] Setup an initial working app | stack:full — plan `001-2026-12-16-initial-app-setup.md`
- [x] Import positions and trades from the generic CSV | stack:full — plan `002-2026-12-16-csv-import.md`
- [x] Market prices: quotes from Finnhub (US) and a TASE stub, background polling, market hours, and portfolio value, daily P&L and exposure | stack:full — plan `003-2026-12-16-market-prices.md`
- [x] Rules: max % in one stock, max % in one sector/country/currency, alert at -X% from average buy price, with violations on the dashboard | stack:full — plan `005-2026-12-16-rules.md`
- [x] Natural-language rules: type a rule in Hebrew, Claude translates it to a structured rule, you preview and approve before it is saved | stack:full — plan `004-2026-12-16-natural-language-rules.md`
