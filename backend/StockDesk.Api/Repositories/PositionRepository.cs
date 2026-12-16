using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public class PositionRepository(StockDeskDbContext db) : IPositionRepository
{
    public async Task<IReadOnlyList<Position>> ListAsync(CancellationToken ct) =>
        await db.Positions.AsNoTracking().OrderBy(p => p.Broker).ThenBy(p => p.Symbol).ToListAsync(ct);

    public async Task ReplaceForBrokersAsync(IReadOnlyCollection<Position> positions, CancellationToken ct)
    {
        var brokers = positions.Select(p => p.Broker).Distinct().ToList();
        var existing = await db.Positions.Where(p => brokers.Contains(p.Broker)).ToListAsync(ct);
        db.Positions.RemoveRange(existing);
        db.Positions.AddRange(positions);
        await db.SaveChangesAsync(ct);
    }
}
