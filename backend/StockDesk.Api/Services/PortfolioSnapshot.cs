using StockDesk.Api.Models;

namespace StockDesk.Api.Services;

/// <summary>A position together with its stored quote.</summary>
public sealed record PricedPosition(Position Position, Quote Quote)
{
    public decimal Value => Position.Quantity * Quote.Price;
    public decimal DayPnl => Quote.PreviousClose > 0 ? Position.Quantity * (Quote.Price - Quote.PreviousClose) : 0m;
}

/// <summary>
/// The portfolio as numbers, built from stored positions and quotes only (never a provider call).
/// The dashboard and the rules both read it, so they cannot disagree.
/// </summary>
public sealed class PortfolioSnapshot
{
    private PortfolioSnapshot(IReadOnlyList<Position> positions, IReadOnlyList<PricedPosition> priced, decimal? rate)
    {
        Positions = positions;
        Priced = priced;
        Rate = rate;
        // USD can only be combined with ILS through the manual rate.
        FxMissing = priced.Any(x => x.Position.Currency != Currency.Ils) && rate is null;
        if (!FxMissing && priced.Count > 0)
        {
            TotalValueIls = priced.Sum(x => ToIls(x.Value, x.Position.Currency));
            TotalDayPnlIls = priced.Sum(x => ToIls(x.DayPnl, x.Position.Currency));
        }
    }

    public IReadOnlyList<Position> Positions { get; }
    public IReadOnlyList<PricedPosition> Priced { get; }

    /// <summary>Manual ILS per 1 USD, or null when not set.</summary>
    public decimal? Rate { get; }

    /// <summary>A priced USD position exists and no rate is set, so no combined figure can be computed.</summary>
    public bool FxMissing { get; }

    public decimal? TotalValueIls { get; }
    public decimal? TotalDayPnlIls { get; }
    public int PositionsWithoutPrice => Positions.Count - Priced.Count;

    public static PortfolioSnapshot Build(IEnumerable<Position> positions, IEnumerable<Quote> quotes, decimal usdIls)
    {
        var all = positions.ToList();
        var stored = quotes.ToDictionary(q => (q.Symbol, q.Market));
        var priced = all
            .Where(p => stored.ContainsKey((p.Symbol, p.Market)))
            .Select(p => new PricedPosition(p, stored[(p.Symbol, p.Market)]))
            .ToList();
        return new PortfolioSnapshot(all, priced, usdIls > 0 ? usdIls : null);
    }

    /// <summary>Converts to ILS. Only call when <see cref="FxMissing"/> is false.</summary>
    public decimal ToIls(decimal amount, Currency currency) =>
        currency == Currency.Ils ? amount : amount * Rate!.Value;

    /// <summary>Share of the combined value, 0-100. Only call when <see cref="TotalValueIls"/> is set and positive.</summary>
    public decimal PercentOfTotal(IEnumerable<PricedPosition> part) =>
        part.Sum(x => ToIls(x.Value, x.Position.Currency)) / TotalValueIls!.Value * 100m;
}
