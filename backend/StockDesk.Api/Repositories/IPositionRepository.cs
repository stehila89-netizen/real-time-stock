using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public interface IPositionRepository
{
    Task<IReadOnlyList<Position>> ListAsync(CancellationToken ct);
}
