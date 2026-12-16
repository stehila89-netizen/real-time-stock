using StockDesk.Api.Models;

namespace StockDesk.Api.Services.Rules;

/// <summary>Helpers shared by the evaluators of rules that may target one stock or every stock.</summary>
internal static class RuleScope
{
    /// <summary>The priced positions a stock rule applies to, grouped by symbol, or the reason it cannot be checked.</summary>
    public static (List<IGrouping<string, PricedPosition>>? Groups, string? Reason) Stocks(Rule rule, PortfolioSnapshot snapshot)
    {
        if (rule.Symbol is not null && !snapshot.Positions.Any(p => Same(p.Symbol, rule.Symbol)))
            return (null, NotChecked.SymbolNotHeld);

        var scoped = snapshot.Priced.Where(x => rule.Symbol is null || Same(x.Position.Symbol, rule.Symbol)).ToList();
        if (scoped.Count == 0)
            return (null, NotChecked.NoPrices);

        return (scoped.GroupBy(x => x.Position.Symbol, StringComparer.OrdinalIgnoreCase).ToList(), null);
    }

    public static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
