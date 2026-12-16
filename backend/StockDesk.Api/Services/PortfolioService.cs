using StockDesk.Api.Dtos;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services;

public class PortfolioService(IPositionRepository positions, TimeProvider clock) : IPortfolioService
{
    // Setup plan: no quotes exist yet, so values and exposure stay empty.
    // Totals, daily P&L and exposure arrive with the quotes and import plans.
    public async Task<PortfolioDto> GetAsync(CancellationToken ct)
    {
        var all = await positions.ListAsync(ct);
        var none = Array.Empty<ExposureItemDto>();
        return new PortfolioDto(
            clock.GetUtcNow(),
            all.Count,
            Array.Empty<CurrencyTotalDto>(),
            new ExposureDto(none, none, none, none));
    }
}
