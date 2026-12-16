using StockDesk.Api.Dtos;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services;

public class PositionService(IPositionRepository positions, IQuoteRepository quotes) : IPositionService
{
    public async Task<IReadOnlyList<PositionDto>> ListAsync(CancellationToken ct)
    {
        var all = await positions.ListAsync(ct);
        var stored = (await quotes.ListAsync(ct)).ToDictionary(q => (q.Symbol, q.Market));

        return all.Select(p =>
        {
            if (!stored.TryGetValue((p.Symbol, p.Market), out var q))
                return new PositionDto(
                    p.Id, p.Broker.ToString(), p.Symbol, p.Market.ToString(), p.Quantity, p.AvgBuyPrice,
                    p.Currency.ToString(), p.Sector, p.Country, p.UpdatedAt,
                    null, null, null, null, null, false, false);

            return new PositionDto(
                p.Id, p.Broker.ToString(), p.Symbol, p.Market.ToString(), p.Quantity, p.AvgBuyPrice,
                p.Currency.ToString(), p.Sector, p.Country, p.UpdatedAt,
                q.Price, p.Quantity * q.Price, QuoteService.DayChangePercent(q),
                p.Quantity * (q.Price - q.PreviousClose), q.AsOf, q.IsStub, q.IsStale);
        }).ToList();
    }
}
