using StockDesk.Api.Models;

namespace StockDesk.Api.Services.Rules;

/// <summary>Violation when a sector, country or currency is above the limit (exactly at the limit is fine).</summary>
public class MaxGroupEvaluator : IRuleEvaluator
{
    public RuleType Type => RuleType.MaxGroup;

    public RuleEvaluation Evaluate(Rule rule, PortfolioSnapshot snapshot)
    {
        var value = rule.GroupValue ?? string.Empty;
        var inGroup = snapshot.Positions.Where(p => Matches(rule.GroupKind, value, p)).ToList();
        if (inGroup.Count == 0)
            return RuleEvaluation.Skipped(rule, NotChecked.GroupEmpty);

        var priced = snapshot.Priced.Where(x => Matches(rule.GroupKind, value, x.Position)).ToList();
        if (priced.Count == 0)
            return RuleEvaluation.Skipped(rule, NotChecked.NoPrices);
        if (snapshot.FxMissing)
            return RuleEvaluation.Skipped(rule, NotChecked.FxMissing);
        if (snapshot.TotalValueIls is not > 0)
            return RuleEvaluation.Skipped(rule, NotChecked.NoPrices);

        var percent = snapshot.PercentOfTotal(priced);
        if (percent <= rule.Threshold)
            return RuleEvaluation.Checked(rule, []);
        return RuleEvaluation.Checked(rule, [new ViolationFact(value, percent, priced.Any(x => x.Quote.IsStub))]);
    }

    private static bool Matches(GroupKind? kind, string value, Position p) => kind switch
    {
        GroupKind.Sector => p.Sector is not null && RuleScope.Same(p.Sector, value),
        GroupKind.Country => p.Country is not null && RuleScope.Same(p.Country, value),
        GroupKind.Currency => RuleScope.Same(p.Currency.ToString(), value),
        _ => false,
    };
}
