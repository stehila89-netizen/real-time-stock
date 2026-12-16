using StockDesk.Api.Dtos;

namespace StockDesk.Api.Services;

public interface IRuleEvaluationService
{
    /// <summary>Evaluates every enabled rule on the current stored data.</summary>
    Task<ViolationsDto> EvaluateAsync(CancellationToken ct);
}
