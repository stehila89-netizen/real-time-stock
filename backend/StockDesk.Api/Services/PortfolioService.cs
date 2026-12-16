using Microsoft.Extensions.Options;
using StockDesk.Api.Dtos;
using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services;

public class PortfolioService(
    IPositionRepository positions,
    IQuoteRepository quotes,
    IOptions<FxOptions> fx,
    TimeProvider clock) : IPortfolioService
{
    public const string UnknownKey = "unknown";

    private sealed record Priced(Position Position, Quote Quote)
    {
        public decimal Value => Position.Quantity * Quote.Price;
        public decimal DayPnl => Quote.PreviousClose > 0 ? Position.Quantity * (Quote.Price - Quote.PreviousClose) : 0m;
    }

    // Reads stored quotes only: a screen request never triggers a provider call.
    public async Task<PortfolioDto> GetAsync(CancellationToken ct)
    {
        var all = await positions.ListAsync(ct);
        var stored = (await quotes.ListAsync(ct)).ToDictionary(q => (q.Symbol, q.Market));

        var priced = all
            .Where(p => stored.ContainsKey((p.Symbol, p.Market)))
            .Select(p => new Priced(p, stored[(p.Symbol, p.Market)]))
            .ToList();

        var rate = fx.Value.UsdIls > 0 ? fx.Value.UsdIls : (decimal?)null;
        var totals = priced
            .GroupBy(x => x.Position.Currency)
            .OrderBy(g => g.Key)
            .Select(g => new CurrencyTotalDto(g.Key.ToString(), g.Sum(x => x.Value), g.Sum(x => x.DayPnl)))
            .ToList();

        // Combined figures need every priced position in ILS; USD needs the manual rate.
        var convertible = priced.All(x => x.Position.Currency == Currency.Ils || rate is not null);
        var fxMissing = !convertible;
        decimal? totalValue = null;
        decimal? totalDayPnl = null;
        var exposure = new ExposureDto([], [], [], []);

        if (convertible && priced.Count > 0)
        {
            totalValue = priced.Sum(x => ToIls(x.Value, x.Position.Currency, rate));
            totalDayPnl = priced.Sum(x => ToIls(x.DayPnl, x.Position.Currency, rate));
            exposure = BuildExposure(priced, totalValue.Value, rate);
        }

        return new PortfolioDto(
            clock.GetUtcNow(),
            all.Count,
            all.Count - priced.Count,
            totals,
            totalValue,
            totalDayPnl,
            rate,
            fxMissing,
            priced.Any(x => x.Quote.IsStub),
            priced.Any(x => x.Quote.IsStale),
            priced.Count > 0 ? priced.Min(x => x.Quote.AsOf) : null,
            exposure);
    }

    private static decimal ToIls(decimal amount, Currency currency, decimal? rate) =>
        currency == Currency.Ils ? amount : amount * rate!.Value;

    private static ExposureDto BuildExposure(List<Priced> priced, decimal total, decimal? rate)
    {
        if (total <= 0)
            return new ExposureDto([], [], [], []);

        IReadOnlyList<ExposureItemDto> By(Func<Priced, string> key) => priced
            .GroupBy(key)
            .Select(g => new ExposureItemDto(
                g.Key,
                Math.Round(g.Sum(x => ToIls(x.Value, x.Position.Currency, rate)) / total * 100m, 4)))
            .OrderByDescending(i => i.Percent)
            .ThenBy(i => i.Key, StringComparer.Ordinal)
            .ToList();

        return new ExposureDto(
            By(x => x.Position.Symbol),
            By(x => string.IsNullOrWhiteSpace(x.Position.Sector) ? UnknownKey : x.Position.Sector!),
            By(x => string.IsNullOrWhiteSpace(x.Position.Country) ? UnknownKey : x.Position.Country!),
            By(x => x.Position.Currency.ToString()));
    }
}
