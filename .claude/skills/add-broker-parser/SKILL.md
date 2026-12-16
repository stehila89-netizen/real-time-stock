---
name: add-broker-parser
description: Add a parser for a new broker's export file (CSV/Excel) behind IBrokerImportParser. Use when supporting a new broker or a new export format. Covers the parser, anonymized sample file, tests, DI registration and the import screen option.
---

# Add a broker parser

One parser per broker format, behind `IBrokerImportParser`. Existing: `GenericCsv` (the StockDesk format, see `.doc/architecture.md`).

## Before you start
- Ask the user for a **real export** and anonymize it. If none exists, build on the generic format and mark the parser `Provisional` in its XML doc — never present an invented layout as the broker's real one.
- Read-only: parsers read files only. No broker login, no passwords (`safety.md`).

## Steps
1. **Format id** — add a value to the `ImportFormat` enum (`Models/`), e.g. `Colmex`.
2. **Parser** — `backend/StockDesk.Api/Parsers/<Broker>ImportParser.cs`, implementing `IBrokerImportParser`:
   - `ImportFormat Format { get; }`
   - `bool CanParse(string fileName, ReadOnlySpan<byte> head)` — detect by extension and header row, never by guessing content.
   - `Task<ImportResult> ParseAsync(Stream file, CancellationToken ct)` — returns positions and trades plus per-row errors; one bad row never aborts the file.
3. **Normalize at the boundary**: invariant-culture numbers, ISO dates, UTF-8 and Windows-1255 (Hebrew exports), BOM, Excel via a reader library. TASE prices in agorot → ILS ÷100 (`market-data.md`). Map to `Market` and `Currency`.
4. **Sample file** — `backend/StockDesk.Tests/Samples/<broker>-positions.csv` (and `-trades` if the export has them). Anonymized: fake symbols mix, fake account ids, round values.
5. **Tests** — `backend/StockDesk.Tests/Parsers/<Broker>ImportParserTests.cs`: happy path against the sample; wrong header → `CanParse` false; empty file; bad row reported with line number; Hebrew text and agorot conversion; no duplicate trades on re-parse.
6. **DI** — register in `ServiceCollectionExtensions`: `services.AddScoped<IBrokerImportParser, <Broker>ImportParser>()`. `ImportService` picks the parser by `Format` or `CanParse`; it must not reference a concrete parser.
7. **Frontend** — add the option to the import screen's format select (Hebrew label) and to the `ImportFormat` type in `models/import-format.model.ts`.
8. **Docs** — add the format to `.doc/architecture.md` (import section) and any new term to `.doc/glossary.md`.

## Rules
- Never log row contents or account ids. Never keep the uploaded file after parsing.
- Import of positions is a snapshot per broker (replaces that broker's positions in one transaction); trades are upserted by `ExternalId`.
- Run `dotnet test backend` and `npm run typecheck` before reporting done.
