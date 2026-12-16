using StockDesk.Api.Models;
using StockDesk.Api.Providers;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Providers;

public class TaseStubMarketDataProviderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Agorot_are_divided_by_one_hundred_at_the_provider_boundary()
    {
        Assert.Equal(48.35m, AgorotConverter.ToIls(4835m));
        Assert.Equal(1450m, AgorotConverter.ToIls(145_000m));
        Assert.Equal(0.5m, AgorotConverter.ToIls(50m));
    }

    [Fact]
    public async Task Stub_quotes_are_ils_flagged_as_stub_and_never_in_agorot()
    {
        var provider = new TaseStubMarketDataProvider(new MutableClock(Now));

        var quote = await provider.GetQuoteAsync("TEVA", CancellationToken.None);

        Assert.NotNull(quote);
        Assert.True(quote.IsStub);
        Assert.Equal(Currency.Ils, quote.Currency);
        Assert.Equal(Market.Tase, quote.Market);
        Assert.Equal(Now, quote.AsOf);
        // Whole agorot became ILS with at most two decimals, and the size is a share price in ILS, not agorot.
        Assert.Equal(quote.Price, Math.Round(quote.Price, 2));
        Assert.InRange(quote.Price, 10m, 1_000m);
    }

    [Fact]
    public async Task Stub_is_deterministic_for_the_same_symbol_and_time()
    {
        var provider = new TaseStubMarketDataProvider(new MutableClock(Now));

        var first = await provider.GetQuoteAsync("NICE", CancellationToken.None);
        var second = await provider.GetQuoteAsync("NICE", CancellationToken.None);
        var other = await provider.GetQuoteAsync("ESLT", CancellationToken.None);

        Assert.Equal(first, second);
        Assert.NotEqual(first!.PreviousClose, other!.PreviousClose);
    }

    [Fact]
    public async Task Stub_price_moves_over_time()
    {
        var clock = new MutableClock(Now);
        var provider = new TaseStubMarketDataProvider(clock);
        var prices = new HashSet<decimal>();
        for (var i = 0; i < 20; i++)
        {
            prices.Add((await provider.GetQuoteAsync("TEVA", CancellationToken.None))!.Price);
            clock.Now = clock.Now.AddSeconds(5);
        }
        Assert.True(prices.Count > 3);
    }
}
