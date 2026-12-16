using StockDesk.Api.Models;

namespace StockDesk.Api.Services.Rules;

/// <summary>Violation when one stock is above the limit (exactly at the limit is fine).</summary>
public class MaxPositionEvaluator : IRuleEvaluator
{
    public RuleType Type => RuleType.MaxPosition;

    public RuleEvaluation Evaluate(Rule rule, PortfolioSnapshot snapshot)
    {
        var (groups, reason) = RuleScope.Stocks(rule, snapshot);
        if (groups is null)
            return RuleEvaluation.Skipped(rule, reason!);
        if (snapshot.FxMissing)
            return RuleEvaluation.Skipped(rule, NotChecked.FxMissing);
        if (snapshot.TotalValueIls is not > 0)
            return RuleEvaluation.Skipped(rule, NotChecked.NoPrices);

        var violations = groups
            .Select(g => new ViolationFact(g.Key, snapshot.PercentOfTotal(g), g.Any(x => x.Quote.IsStub)))
            .Where(v => v.Actual > rule.Threshold)
            .OrderByDescending(v => v.Actual);
        return RuleEvaluation.Checked(rule, violations);
    }
}
