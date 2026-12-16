using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StockDesk.Api.Models;
using StockDesk.Api.Options;

namespace StockDesk.Api.Providers;

/// <summary>US quotes from Finnhub's /quote endpoint (USD, delayed per the free tier).</summary>
public class FinnhubMarketDataProvider(
    HttpClient http,
    IOptions<FinnhubOptions> options,
    FinnhubRateLimiter limiter) : IMarketDataProvider
{
    public Market Market => Market.Us;
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.ApiKey);
    public int? MaxCallsPerMinute => limiter.MaxCallsPerMinute;

    public async Task<ProviderQuote?> GetQuoteAsync(string symbol, CancellationToken ct)
    {
        if (!IsConfigured)
            throw new MarketDataException("Finnhub is not configured");
        if (!limiter.TryAcquire())
            throw new MarketDataException("Finnhub call budget used up", rateLimited: true);

        // The key travels in a header, never in the URL, so it cannot end up in logs.
        using var request = new HttpRequestMessage(HttpMethod.Get, $"quote?symbol={Uri.EscapeDataString(symbol)}");
        request.Headers.Add("X-Finnhub-Token", options.Value.ApiKey);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new MarketDataException("Finnhub request failed", inner: ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new MarketDataException("Finnhub request timed out", inner: ex);
        }

        using (response)
        {
            if ((int)response.StatusCode == 429)
                throw new MarketDataException("Finnhub rate limit reached", rateLimited: true);
            if (!response.IsSuccessStatusCode)
                throw new MarketDataException($"Finnhub answered {(int)response.StatusCode}");

            await using var body = await response.Content.ReadAsStreamAsync(ct);
            try
            {
                using var json = await JsonDocument.ParseAsync(body, cancellationToken: ct);
                var root = json.RootElement;
                var price = Number(root, "c");
                var previousClose = Number(root, "pc");
                var timestamp = (long)Number(root, "t");

                // Unknown symbols come back as all zeros: no price, not a failure.
                if (price <= 0 || timestamp <= 0)
                    return null;

                return new ProviderQuote(
                    symbol,
                    Market.Us,
                    price,
                    previousClose,
                    Currency.Usd,
                    DateTimeOffset.FromUnixTimeSeconds(timestamp),
                    IsStub: false);
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
            {
                throw new MarketDataException("Finnhub returned an unreadable answer", inner: ex);
            }
        }
    }

    private static decimal Number(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? decimal.Parse(value.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture)
            : 0m;
}
