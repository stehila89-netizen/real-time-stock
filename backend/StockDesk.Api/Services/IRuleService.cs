using StockDesk.Api.Dtos;

namespace StockDesk.Api.Services;

/// <summary>Outcome of a create or update: the rule, or validation errors, or "not found".</summary>
public record RuleResult(RuleDto? Rule, IReadOnlyList<string> Errors, bool NotFound = false)
{
    public bool Succeeded => Rule is not null;
}

public interface IRuleService
{
    Task<IReadOnlyList<RuleDto>> ListAsync(CancellationToken ct);
    Task<RuleResult> CreateAsync(RuleRequestDto request, CancellationToken ct);
    Task<RuleResult> UpdateAsync(int id, RuleRequestDto request, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}
