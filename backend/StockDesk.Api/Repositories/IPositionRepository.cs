using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public interface IPositionRepository
{
    Task<IReadOnlyList<Position>> ListAsync(CancellationToken ct);

    /// <summary>
    /// Replaces every position of the brokers that appear in <paramref name="positions"/> and leaves
    /// other brokers untouched. Delete and insert happen in one SaveChanges, so it is atomic.
    /// </summary>
    Task ReplaceForBrokersAsync(IReadOnlyCollection<Position> positions, CancellationToken ct);
}
