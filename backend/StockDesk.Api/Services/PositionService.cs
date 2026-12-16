using StockDesk.Api.Dtos;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services;

public class PositionService(IPositionRepository positions) : IPositionService
{
    public async Task<IReadOnlyList<PositionDto>> ListAsync(CancellationToken ct)
    {
        var all = await positions.ListAsync(ct);
        return all
            .Select(p => new PositionDto(
                p.Id, p.Broker.ToString(), p.Symbol, p.Market.ToString(), p.Quantity, p.AvgBuyPrice,
                p.Currency.ToString(), p.Sector, p.Country, p.UpdatedAt))
            .ToList();
    }
}
