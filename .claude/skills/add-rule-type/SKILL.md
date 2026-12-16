---
name: add-rule-type
description: Add a new rule type to the rules engine, from model to screen. Use when the user wants a new kind of rule (for example a new limit or alert threshold). Covers the enum, parameters, evaluator, violation text, API, SignalR event, Hebrew form and tests.
---

# Add a rule type

MVP types: `MaxPosition` (max % of portfolio in one stock), `MaxGroup` (max % in one sector/country/currency), `Drawdown` (alert at −X% from average buy price). Rules are the user's own — the app reports violations, never advice (`safety.md`).

## Steps
1. **Define it** in `.doc/glossary.md` (term, short form) and write one sentence: what is measured, against what, when is it violated. Decide the boundary: is exactly-at-threshold a violation? (default: no, strictly beyond).
2. **Model** — add a value to the `RuleType` enum and a parameter shape to `Models/` (`Threshold`, optional `Scope`/`Dimension`). If the schema changes: `dotnet ef migrations add <Name> --project backend/StockDesk.Api` (`dotnet.md`).
3. **Evaluator** — `Services/Rules/<Type>RuleEvaluator.cs` implementing `IRuleEvaluator` (`bool Handles(RuleType)`, `IReadOnlyList<Violation> Evaluate(Rule, PortfolioSnapshot)`), pure and synchronous: no DB, no network. Register in DI; `RuleEvaluationService` runs all evaluators and must not know concrete types.
4. **Money**: use the snapshot's values already converted with `Fx:UsdIls`; use the `decimal` type; use native-currency prices for per-stock drawdown.
5. **Violation message** — built from data only, in Hebrew, no advice: "מניה X היא 12.4% מהתיק; הכלל שלך: עד 10%". Not "מומלץ למכור".
6. **API** — extend the rule DTO and validation (threshold range, required scope). Routes stay singular: `/api/rule`, `/api/violation`. New violations are pushed on the `ViolationRaised` SignalR event.
7. **Frontend** — add the type to `models/rule.model.ts`, the type option and parameter fields to the rule form (the "add rule" button stays at the top), and render violations in the rules screen and dashboard with the shared violation component. All text Hebrew, RTL-safe.
8. **Tests** — evaluator unit tests: below / exactly at / above threshold, empty portfolio, mixed currencies, missing quote (no violation, flagged stale), multiple positions. API validation tests. A component test for the form.
9. **Docs** — glossary, `.doc/architecture.md` (rules section), `.doc/product-definition.md` if scope changed.

Run `dotnet test backend`, `npm test` and `npm run typecheck` before reporting done.
