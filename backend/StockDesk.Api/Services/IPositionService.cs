using StockDesk.Api.Dtos;

namespace StockDesk.Api.Services;

public interface IPositionService
{
    Task<IReadOnlyList<PositionDto>> ListAsync(CancellationToken ct);
}
