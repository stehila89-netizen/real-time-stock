using StockDesk.Api.Models;

namespace StockDesk.Api.Providers;

/// <summary>A quote as a provider reports it, already normalized: ILS (not agorot), UTC timestamp.</summary>
public record ProviderQuote(
    string Symbol,
    Market Market,
    decimal Price,
    decimal PreviousClose,
    Currency Currency,
    DateTimeOffset AsOf,
    bool IsStub);

/// <summary>One provider serves one market. Prices only: this interface can never trade.</summary>
public interface IMarketDataProvider
{
    Market Market { get; }

    /// <summary>False when the provider cannot work yet (for example no API key). The poller skips it.</summary>
    bool IsConfigured { get; }

    /// <summary>Calls the provider allows per minute, or null when there is no limit.</summary>
    int? MaxCallsPerMinute { get; }

    /// <summary>Returns null when the provider has no price for the symbol. Throws <see cref="MarketDataException"/> on failure.</summary>
    Task<ProviderQuote?> GetQuoteAsync(string symbol, CancellationToken ct);
}

/// <summary>A provider call failed. The message never contains keys or URLs with keys.</summary>
public class MarketDataException(string message, bool rateLimited = false, Exception? inner = null)
    : Exception(message, inner)
{
    public bool RateLimited { get; } = rateLimited;
}
