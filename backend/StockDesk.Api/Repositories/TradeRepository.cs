using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public class TradeRepository(StockDeskDbContext db) : ITradeRepository
{
    public async Task<int> AddMissingAsync(IReadOnlyCollection<Trade> trades, CancellationToken ct)
    {
        var brokers = trades.Select(t => t.Broker).Distinct().ToList();
        var stored = await db.Trades
            .Where(t => brokers.Contains(t.Broker))
            .Select(t => new { t.Broker, t.ExternalId })
            .ToListAsync(ct);
        var known = stored.Select(t => (t.Broker, t.ExternalId)).ToHashSet();

        var missing = trades.Where(t => !known.Contains((t.Broker, t.ExternalId))).ToList();
        db.Trades.AddRange(missing);
        await db.SaveChangesAsync(ct);
        return missing.Count;
    }
}
