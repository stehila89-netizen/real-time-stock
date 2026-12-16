using StockDesk.Api.Models;

namespace StockDesk.Api.Providers;

/// <summary>
/// Fake TASE prices until a real provider exists. Deterministic: the same symbol at the same time gives the
/// same price, and the price drifts every few seconds so live updates are visible. Always flagged as a stub.
/// </summary>
public class TaseStubMarketDataProvider(TimeProvider clock) : IMarketDataProvider
{
    private const int BucketSeconds = 5;

    public Market Market => Market.Tase;
    public bool IsConfigured => true;
    public int? MaxCallsPerMinute => null;

    public Task<ProviderQuote?> GetQuoteAsync(string symbol, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var seed = StableHash(symbol);
        var baseAgorot = 2_000 + seed % 80_000;                         // 20.00 .. 820.00 ILS
        var bucket = now.ToUnixTimeSeconds() / BucketSeconds;
        var swing = Math.Sin(bucket / 6.0 + seed % 17);                  // -1 .. 1
        var currentAgorot = (long)Math.Round(baseAgorot * (1 + 0.02 * swing));

        // The "provider" speaks agorot; everything past this point is ILS.
        var quote = new ProviderQuote(
            symbol,
            Market.Tase,
            AgorotConverter.ToIls(currentAgorot),
            AgorotConverter.ToIls(baseAgorot),
            Currency.Ils,
            now,
            IsStub: true);
        return Task.FromResult<ProviderQuote?>(quote);
    }

    private static long StableHash(string text)
    {
        long hash = 17;
        foreach (var c in text)
            hash = (hash * 31 + c) % 1_000_003;
        return hash;
    }
}
