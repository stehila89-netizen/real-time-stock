# Glossary

## Purpose
- Define canonical domain terms and approved short forms used across code, API routes, docs, and plans.

## Core Terms
Use the canonical term in code and routes; the UI shows the Hebrew label. Never use the "avoid" words for the same concept.

| Term | Code / route | Hebrew UI | Definition | Avoid |
|---|---|---|---|---|
| Stock | `Stock`, `symbol` | מניה | A tradable security on TASE or a US exchange, identified by `symbol` and `Market`. Holds sector and country. | security, ticker, instrument, equity |
| Market | `Market` (`Tase`, `Us`) | שוק | The venue group that decides provider, calendar, time zone and currency. | exchange, region |
| Broker | `Broker` (`Meitav`, `Colmex`) | ברוקר | Where a position or trade was held. | account, platform |
| Position | `Position`, `/api/position` | פוזיציה | Quantity of one stock at one broker, with average buy price. | holding, lot |
| Portfolio | `Portfolio`, `/api/portfolio` | תיק | All positions of both brokers combined. Totals, daily P&L and exposure. | account, wallet |
| Quote | `Quote`, `/api/quote` | מחיר | Latest price of a stock with `asOf`, previous close, currency, `isStub` and `isStale` (volume arrives with the watchlist). | tick, price point |
| Watch | `Watch`, `/api/watch` | מעקב | One stock on the watchlist. The screen is called "watchlist". | favorite, tracked item |
| Rule | `Rule`, `/api/rule` | חוק | A condition the user defined about their own portfolio. Types: `MaxPosition`, `MaxGroup`, `Drawdown`. | alert rule, policy, limit |
| Violation | `Violation`, `/api/violation` | חריגה | A rule currently broken, with the measured value and the limit. | alert, warning, breach |
| Trade | `Trade`, `/api/trade` | עסקה | One executed buy or sell, with `entryReason` / `exitReason`. The journal is a list of trades. | journal entry, transaction, order |
| Import | `Import`, `/api/import` | ייבוא | Uploading a broker export file. A positions import is a per-broker snapshot. | upload, sync |
| Parser | `IBrokerImportParser` | — | Turns one broker's file format into positions and trades. | reader, importer |
| Import format | `ImportFormat` (`GenericCsv`) | פורמט ייבוא | Which file layout a parser reads. A format is a layout, not a broker; the file's `broker` column says whose data it is. | file type |
| External id | `ExternalId` | מזהה חיצוני | The broker's own id of a trade. With the broker it makes a trade unique, so re-importing never duplicates. | trade id, reference |
| Provider | `IMarketDataProvider` | — | A source of quotes, profiles and volume for one market. | feed, source, API client |
| Exposure | `Exposure` | חשיפה | Share of portfolio value along one dimension: stock, sector, country or currency. | allocation, weight |
| Daily P&L | `DayPnl` | רווח/הפסד יומי | Value change versus the previous close. | daily gain |
| Unusual volume | `volumeRatio` | נפח חריג | Today's volume divided by the 20-day average. The app shows the ratio and flags above a configured threshold. | volume spike |
| Agorot | `Agorot` | אגורות | 1/100 ILS. TASE quotes use it; converted to ILS at the provider boundary. | cents |
| Poll | `Poll` | — | One cycle of fetching quotes and evaluating rules. | refresh, tick |
| Rule | `Rule` | חוק | A limit the user set on their own portfolio: type, optional symbol or group, threshold in percent. Stored. | alert, policy |
| Violation | `Violation` | הפרה | A fact: an enabled rule is broken on the current prices. Computed, never stored. | alert, warning |
| Rule preview | `RulePreview` | תצוגה מקדימה של כלל | A rule Claude translated from the user's sentence and the server validated. Not stored until the user presses "שמירה". | draft rule, suggestion |
| Rule parse result | `RuleParseResult` | — | Outcome of translating a sentence: a validated rule, or an error code (`rule_unclear`, `rule_unknown_symbol`, `rule_value_invalid`, `parser_unavailable`) with a Hebrew message. | |
| Dashboard | feature folder `portfolio` | לוח בקרה | The screen showing the portfolio. | home |

Currencies: `Ils`, `Usd`. MVP converts with the single manual rate `Fx:UsdIls`.

## Naming Alignment
- Keep this glossary aligned with naming decisions in `../.claude/rules/naming.md`.
- If a new domain term is introduced, add it here before broad usage.
- Avoid synonyms for existing terms unless explicitly approved and documented here.
