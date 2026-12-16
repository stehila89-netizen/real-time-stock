using StockDesk.Api.Models;

namespace StockDesk.Api.Services.Rules;

/// <summary>Violation when a stock's daily change is X% or more below the previous close. Needs no exchange rate.</summary>
public class DailyChangeEvaluator : IRuleEvaluator
{
    public RuleType Type => RuleType.DailyChange;

    public RuleEvaluation Evaluate(Rule rule, PortfolioSnapshot snapshot)
    {
        var (groups, reason) = RuleScope.Stocks(rule, snapshot);
        if (groups is null)
            return RuleEvaluation.Skipped(rule, reason!);

        var violations = new List<ViolationFact>();
        foreach (var group in groups)
        {
            var quote = group.First().Quote;
            if (quote.PreviousClose <= 0)
                continue;
            var change = (quote.Price - quote.PreviousClose) / quote.PreviousClose * 100m;
            if (change <= -rule.Threshold)
                violations.Add(new ViolationFact(group.Key, change, quote.IsStub));
        }
        return RuleEvaluation.Checked(rule, violations.OrderBy(v => v.Actual));
    }
}
