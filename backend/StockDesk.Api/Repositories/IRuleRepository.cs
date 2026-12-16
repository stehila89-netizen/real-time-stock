using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public interface IRuleRepository
{
    Task<IReadOnlyList<Rule>> ListAsync(CancellationToken ct);

    /// <summary>The returned rule is tracked: change it and call <see cref="SaveAsync"/>.</summary>
    Task<Rule?> FindAsync(int id, CancellationToken ct);

    Task AddAsync(Rule rule, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}
