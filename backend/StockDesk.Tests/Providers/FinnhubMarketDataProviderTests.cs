using System.Net;
using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Providers;

namespace StockDesk.Tests.Providers;

public class FinnhubMarketDataProviderTests
{
    private const string Key = "test-key-not-real";

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(respond(request));
        }
    }

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body) };

    private static FinnhubMarketDataProvider Provider(FakeHandler handler, string apiKey = Key, int limit = 50) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://finnhub.test/api/v1/") },
            Microsoft.Extensions.Options.Options.Create(new FinnhubOptions { ApiKey = apiKey, MaxCallsPerMinute = limit }),
            new FinnhubRateLimiter(limit));

    private const string AppleJson = """{"c":261.74,"d":2.29,"dp":0.8826,"h":263.31,"l":260.68,"o":261.07,"pc":259.45,"t":1700000000}""";

    [Fact]
    public async Task A_quote_is_mapped_to_usd_with_the_provider_timestamp()
    {
        var handler = new FakeHandler(_ => Json(AppleJson));

        var quote = await Provider(handler).GetQuoteAsync("AAPL", CancellationToken.None);

        Assert.NotNull(quote);
        Assert.Equal("AAPL", quote.Symbol);
        Assert.Equal(Market.Us, quote.Market);
        Assert.Equal(261.74m, quote.Price);
        Assert.Equal(259.45m, quote.PreviousClose);
        Assert.Equal(Currency.Usd, quote.Currency);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1_700_000_000), quote.AsOf);
        Assert.False(quote.IsStub);
    }

    [Fact]
    public async Task The_key_is_sent_in_a_header_and_never_in_the_url()
    {
        var handler = new FakeHandler(_ => Json(AppleJson));

        await Provider(handler).GetQuoteAsync("AAPL", CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.DoesNotContain(Key, request.RequestUri!.ToString());
        Assert.Equal(Key, Assert.Single(request.Headers.GetValues("X-Finnhub-Token")));
        Assert.Equal("/api/v1/quote", request.RequestUri.AbsolutePath);
        Assert.Contains("symbol=AAPL", request.RequestUri.Query);
    }

    [Fact]
    public async Task An_unknown_symbol_returns_null_not_an_error()
    {
        var handler = new FakeHandler(_ => Json("""{"c":0,"d":null,"dp":null,"h":0,"l":0,"o":0,"pc":0,"t":0}"""));

        Assert.Null(await Provider(handler).GetQuoteAsync("NOPE", CancellationToken.None));
    }

    [Fact]
    public async Task Status_429_is_reported_as_rate_limited_and_not_retried()
    {
        var handler = new FakeHandler(_ => Json("{}", HttpStatusCode.TooManyRequests));

        var ex = await Assert.ThrowsAsync<MarketDataException>(() => Provider(handler).GetQuoteAsync("AAPL", CancellationToken.None));

        Assert.True(ex.RateLimited);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task A_server_error_becomes_a_market_data_exception_without_the_key()
    {
        var handler = new FakeHandler(_ => Json("oops", HttpStatusCode.InternalServerError));

        var ex = await Assert.ThrowsAsync<MarketDataException>(() => Provider(handler).GetQuoteAsync("AAPL", CancellationToken.None));

        Assert.False(ex.RateLimited);
        Assert.DoesNotContain(Key, ex.Message);
    }

    [Fact]
    public async Task Garbage_in_the_answer_becomes_a_market_data_exception()
    {
        var handler = new FakeHandler(_ => Json("<html>not json</html>"));

        await Assert.ThrowsAsync<MarketDataException>(() => Provider(handler).GetQuoteAsync("AAPL", CancellationToken.None));
    }

    [Fact]
    public async Task The_call_budget_blocks_calls_over_the_limit_without_reaching_the_network()
    {
        var handler = new FakeHandler(_ => Json(AppleJson));
        var provider = Provider(handler, limit: 2);

        await provider.GetQuoteAsync("A", CancellationToken.None);
        await provider.GetQuoteAsync("B", CancellationToken.None);
        var ex = await Assert.ThrowsAsync<MarketDataException>(() => provider.GetQuoteAsync("C", CancellationToken.None));

        Assert.True(ex.RateLimited);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Without_a_key_the_provider_is_not_configured_and_makes_no_call()
    {
        var handler = new FakeHandler(_ => Json(AppleJson));
        var provider = Provider(handler, apiKey: "");

        Assert.False(provider.IsConfigured);
        await Assert.ThrowsAsync<MarketDataException>(() => provider.GetQuoteAsync("AAPL", CancellationToken.None));
        Assert.Empty(handler.Requests);
    }
}
