using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public interface IQuoteRepository
{
    Task<IReadOnlyList<Quote>> ListAsync(CancellationToken ct);

    /// <summary>Inserts new quotes and overwrites the price fields of existing ones (matched by symbol and market).</summary>
    Task UpsertAsync(IReadOnlyCollection<Quote> quotes, CancellationToken ct);

    /// <summary>Marks the stored quotes of these symbols stale; their price and AsOf stay as they were.</summary>
    Task MarkStaleAsync(Market market, IReadOnlyCollection<string> symbols, CancellationToken ct);
}
