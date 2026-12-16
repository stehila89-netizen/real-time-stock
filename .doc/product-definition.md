# Product Definition

## Purpose
StockDesk is a personal control center for one investor. It joins the portfolios held at two brokers into one view, tracks a watchlist, checks the investor's own rules, and keeps a trade journal.

## Product Vision
One local screen that answers, at a glance: what do I hold across both brokers, how is it doing today, how is it distributed, and am I breaking any of my own rules.

## Problem Statement
The investor trades on TASE and US markets through Meitav Trade and Colmex Pro. Each broker shows only its own part, in different formats and currencies. Concentration, drawdown from buy price and the reasons behind each trade are tracked by hand or not at all.

## Value Proposition
- One unified portfolio from both brokers (via file import, no credentials).
- Exposure by stock, sector, country and currency.
- Rules the investor defines, with violations shown as facts.
- A journal of every trade with the entry and exit reason.
- Read-only and local: it cannot trade, and nothing leaves the machine except market-data requests and, for natural-language rules, the sentence you typed (see `.claude/rules/safety.md`).

## Product Scope
- In scope (MVP):
  - **Dashboard**: total value, daily P&L, exposure by stock / sector / country / currency, current violations.
  - **Watchlist**: price, daily % change, volume vs. 20-day average. Prices delayed up to 15 minutes are acceptable.
  - **Rules**: define rules (by form, or by describing them in Hebrew and approving a preview), see violations. MVP rule types: max % of portfolio in one stock; max % in one sector/country/currency; alert at −X% from average buy price.
  - **Trade journal**: every trade with entry and exit reason. Trades are entered manually or linked from imported trades.
  - **Import**: CSV/Excel upload, one parser per broker behind `IBrokerImportParser`. Generic CSV format and sample file until real broker samples exist.
  - **Live updates** via SignalR; background price polling every minute (configurable) and rule evaluation.
  - Market data behind `IMarketDataProvider`: Finnhub (US) and a TASE stub.
  - Hebrew, RTL, responsive UI.
- Out of scope: everything in the "Deferred" section of `.plan/000-backlog.md` (Claude summaries, phone notifications, Maya, fundamentals, DCF, scanners, flows, backtesting, journal stats, live FX, TradingView links, deployment, direct broker connection), authentication, multi-user, and anything that places orders.

### Hard constraints
- Read-only: never places orders. Never stores broker passwords.
- No investment recommendations in UI text; data, estimates and the user's own rules only.
- API keys in user-secrets only.

## Target Users
- Primary users: the single owner-investor, running the app locally on localhost.
- Secondary users: none. (No accounts, no sharing.)

## Acceptance Criteria
Each criterion must be provable by a test.
- AC01 — Quality gates: `npm run typecheck` is clean and the unit and e2e suites pass; `dotnet build` and `dotnet test` pass.
- AC02 — Import: uploading the sample generic CSV creates the expected positions; re-uploading for the same broker replaces that broker's positions and creates no duplicates; a malformed row is reported with its line number and does not abort the import.
- AC03 — Dashboard: total value, daily P&L and exposure by stock, sector, country and currency match values computed by hand from a fixed fixture; the FX rate used is shown.
- AC04 — Watchlist: each row shows price, daily % change, its `AsOf` time and volume as a multiple of the 20-day average; stub data is labeled as demo.
- AC05 — Rules: each MVP rule type has unit tests at below / exactly-at / above the threshold; a portfolio that breaks "max 10% in one stock" produces a violation naming the stock, its percent and the limit.
- AC06 — Polling: the background service polls at the configured interval, only for open markets, and a provider failure keeps the last quote marked stale.
- AC07 — Live: a new quote and a new violation reach an open browser session over SignalR without reload.
- AC08 — Journal: a trade can be created with entry and exit reason, edited, and linked to an imported trade.
- AC09 — Units: TASE prices quoted in agorot are shown in ILS; a test covers the ÷100 conversion at the provider boundary.
- AC10 — Safety: no API route, service or client can place an order (architecture test); no file in the repo contains an API key (secret scan); the UI contains no recommendation wording.
- AC11 — RTL and consistency: every screen renders with `dir="rtl"` in Hebrew, is usable at 360 px width, and "add" actions appear at the top.
- AC12 — Natural-language rules: a Hebrew sentence is translated into a rule preview that is validated by the server; an unclear request, an unknown symbol or an out-of-range value returns a clear message and no preview; nothing is saved without approval; Claude's instructions and the schema contain no advice wording (tests with a fake parser).
