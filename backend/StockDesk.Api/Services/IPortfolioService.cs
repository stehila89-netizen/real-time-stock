using StockDesk.Api.Dtos;

namespace StockDesk.Api.Services;

public interface IPortfolioService
{
    Task<PortfolioDto> GetAsync(CancellationToken ct);
}
