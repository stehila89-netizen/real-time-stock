using StockDesk.Api.Models;

namespace StockDesk.Api.Services.Rules;

/// <summary>
/// Violation when a stock is X% or more below its average buy price. The average is quantity-weighted
/// across both brokers, in the stock's own currency. Needs no exchange rate.
/// </summary>
public class DrawdownEvaluator : IRuleEvaluator
{
    public RuleType Type => RuleType.Drawdown;

    public RuleEvaluation Evaluate(Rule rule, PortfolioSnapshot snapshot)
    {
        var (groups, reason) = RuleScope.Stocks(rule, snapshot);
        if (groups is null)
            return RuleEvaluation.Skipped(rule, reason!);

        var violations = new List<ViolationFact>();
        foreach (var group in groups)
        {
            var quantity = group.Sum(x => x.Position.Quantity);
            if (quantity <= 0)
                continue;
            var average = group.Sum(x => x.Position.Quantity * x.Position.AvgBuyPrice) / quantity;
            if (average <= 0)
                continue;
            var change = (group.First().Quote.Price - average) / average * 100m;
            if (change <= -rule.Threshold)
                violations.Add(new ViolationFact(group.Key, change, group.Any(x => x.Quote.IsStub)));
        }
        return RuleEvaluation.Checked(rule, violations.OrderBy(v => v.Actual));
    }
}
