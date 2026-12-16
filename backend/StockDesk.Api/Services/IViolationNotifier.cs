namespace StockDesk.Api.Services;

public interface IViolationNotifier
{
    /// <summary>
    /// Re-evaluates the rules and tells open browsers about differences from the last evaluation:
    /// ViolationRaised for new violations, ViolationCleared for ones that disappeared. Never throws.
    /// </summary>
    Task RefreshAsync(CancellationToken ct);
}
