using Microsoft.AspNetCore.SignalR;
using StockDesk.Api.Dtos;
using StockDesk.Api.Hubs;

namespace StockDesk.Api.Services;

public class ViolationNotifier(
    IServiceScopeFactory scopeFactory,
    IHubContext<LiveHub> hub,
    ILogger<ViolationNotifier> log) : IViolationNotifier
{
    public const string RaisedEvent = "ViolationRaised";
    public const string ClearedEvent = "ViolationCleared";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private HashSet<string> _last = [];

    public async Task RefreshAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            using var scope = scopeFactory.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<IRuleEvaluationService>().EvaluateAsync(ct);

            var current = result.Violations.ToDictionary(v => v.Key);
            foreach (var violation in current.Values.Where(v => !_last.Contains(v.Key)))
                await hub.Clients.All.SendAsync(RaisedEvent, violation, ct);
            foreach (var key in _last.Where(k => !current.ContainsKey(k)))
                await hub.Clients.All.SendAsync(ClearedEvent, key, ct);
            _last = [.. current.Keys];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Rule checking must never break an import, a polling cycle or a rule edit. Log the type only.
            log.LogWarning("Rule re-evaluation failed: {Error}", ex.GetType().Name);
        }
        finally
        {
            _gate.Release();
        }
    }
}
