using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public interface ITradeRepository
{
    /// <summary>Adds the trades whose (Broker, ExternalId) is not stored yet and returns how many were added.</summary>
    Task<int> AddMissingAsync(IReadOnlyCollection<Trade> trades, CancellationToken ct);
}
