using Microsoft.Extensions.Options;
using StockDesk.Api.Dtos;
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

    // Reads stored quotes only: a screen request never triggers a provider call.
    public async Task<PortfolioDto> GetAsync(CancellationToken ct)
    {
        var snapshot = PortfolioSnapshot.Build(
            await positions.ListAsync(ct), await quotes.ListAsync(ct), fx.Value.UsdIls);
        var priced = snapshot.Priced;

        var totals = priced
            .GroupBy(x => x.Position.Currency)
            .OrderBy(g => g.Key)
            .Select(g => new CurrencyTotalDto(g.Key.ToString(), g.Sum(x => x.Value), g.Sum(x => x.DayPnl)))
            .ToList();

        var exposure = snapshot.TotalValueIls is > 0
            ? BuildExposure(snapshot)
            : new ExposureDto([], [], [], []);

        return new PortfolioDto(
            clock.GetUtcNow(),
            snapshot.Positions.Count,
            snapshot.PositionsWithoutPrice,
            totals,
            snapshot.TotalValueIls,
            snapshot.TotalDayPnlIls,
            snapshot.Rate,
            snapshot.FxMissing,
            priced.Any(x => x.Quote.IsStub),
            priced.Any(x => x.Quote.IsStale),
            priced.Count > 0 ? priced.Min(x => x.Quote.AsOf) : null,
            exposure);
    }

    private static ExposureDto BuildExposure(PortfolioSnapshot snapshot)
    {
        IReadOnlyList<ExposureItemDto> By(Func<PricedPosition, string> key) => snapshot.Priced
            .GroupBy(key)
            .Select(g => new ExposureItemDto(g.Key, Math.Round(snapshot.PercentOfTotal(g), 4)))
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
