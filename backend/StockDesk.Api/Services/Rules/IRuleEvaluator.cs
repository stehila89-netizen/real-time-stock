using StockDesk.Api.Models;

namespace StockDesk.Api.Services.Rules;

/// <summary>One broken case of a rule. Subject is a symbol or a group value; Actual is a percent.</summary>
public record ViolationFact(string Subject, decimal Actual, bool IsStub);

/// <summary>Why a rule could not be checked. Never means "fine".</summary>
public static class NotChecked
{
    public const string NoPrices = "no_prices";
    public const string FxMissing = "fx_missing";
    public const string SymbolNotHeld = "symbol_not_held";
    public const string GroupEmpty = "no_positions_in_group";
}

/// <summary>Either a list of violations (possibly empty = checked and fine) or the reason it was not checked.</summary>
public record RuleEvaluation(Rule Rule, IReadOnlyList<ViolationFact> Violations, string? NotCheckedReason)
{
    public static RuleEvaluation Checked(Rule rule, IEnumerable<ViolationFact> violations) =>
        new(rule, violations.ToList(), null);

    public static RuleEvaluation Skipped(Rule rule, string reason) => new(rule, [], reason);
}

/// <summary>One implementation per rule type. Works on the snapshot only.</summary>
public interface IRuleEvaluator
{
    RuleType Type { get; }
    RuleEvaluation Evaluate(Rule rule, PortfolioSnapshot snapshot);
}
