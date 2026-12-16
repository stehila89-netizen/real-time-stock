using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using StockDesk.Api.Options;

namespace StockDesk.Api.Providers;

/// <summary>Shared call budget for Finnhub. Never waits and never queues: over budget means "not now".</summary>
public sealed class FinnhubRateLimiter : IDisposable
{
    private readonly SlidingWindowRateLimiter _limiter;

    public FinnhubRateLimiter(IOptions<FinnhubOptions> options)
        : this(options.Value.MaxCallsPerMinute)
    {
    }

    public FinnhubRateLimiter(int maxCallsPerMinute)
    {
        MaxCallsPerMinute = Math.Max(1, maxCallsPerMinute);
        _limiter = new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
        {
            PermitLimit = MaxCallsPerMinute,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = 0,
            AutoReplenishment = true,
        });
    }

    public int MaxCallsPerMinute { get; }

    public bool TryAcquire()
    {
        using var lease = _limiter.AttemptAcquire();
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}
