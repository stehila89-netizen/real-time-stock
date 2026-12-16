using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public class RuleRepository(StockDeskDbContext db) : IRuleRepository
{
    public async Task<IReadOnlyList<Rule>> ListAsync(CancellationToken ct) =>
        await db.Rules.AsNoTracking().OrderBy(r => r.Id).ToListAsync(ct);

    public Task<Rule?> FindAsync(int id, CancellationToken ct) =>
        db.Rules.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task AddAsync(Rule rule, CancellationToken ct)
    {
        db.Rules.Add(rule);
        await db.SaveChangesAsync(ct);
    }

    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var rule = await db.Rules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule is null)
            return false;
        db.Rules.Remove(rule);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
