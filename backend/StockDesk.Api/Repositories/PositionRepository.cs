using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public class PositionRepository(StockDeskDbContext db) : IPositionRepository
{
    public async Task<IReadOnlyList<Position>> ListAsync(CancellationToken ct) =>
        await db.Positions.AsNoTracking().OrderBy(p => p.Symbol).ToListAsync(ct);
}
