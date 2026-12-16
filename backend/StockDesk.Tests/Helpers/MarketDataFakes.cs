using StockDesk.Api.Models;
using StockDesk.Api.Providers;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services;

namespace StockDesk.Tests.Helpers;

public sealed class MutableClock(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = start;
    public override DateTimeOffset GetUtcNow() => Now;
}

public sealed class FakeQuoteRepository(params Quote[] items) : IQuoteRepository
{
    public Task<IReadOnlyList<Quote>> ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Quote>>(items);
    public Task UpsertAsync(IReadOnlyCollection<Quote> quotes, CancellationToken ct) => throw new NotSupportedException();
    public Task MarkStaleAsync(Market market, IReadOnlyCollection<string> symbols, CancellationToken ct) => throw new NotSupportedException();
}

public sealed class FakeMarketDataProvider(Market market) : IMarketDataProvider
{
    public Market Market => market;
    public bool IsConfigured { get; set; } = true;
    public int? MaxCallsPerMinute { get; set; }
    public bool Fail { get; set; }
    public bool FailRateLimited { get; set; }
    public decimal PriceFor { get; set; } = 100m;
    public List<string> Calls { get; } = [];

    public Task<ProviderQuote?> GetQuoteAsync(string symbol, CancellationToken ct)
    {
        Calls.Add(symbol);
        if (FailRateLimited)
            throw new MarketDataException("limited", rateLimited: true);
        if (Fail)
            throw new MarketDataException("boom");
        var currency = market == Market.Tase ? Currency.Ils : Currency.Usd;
        return Task.FromResult<ProviderQuote?>(new ProviderQuote(
            symbol, market, PriceFor, PriceFor - 1, currency, new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero), IsStub: market == Market.Tase));
    }
}

public sealed class FakeCalendar : IMarketCalendarService
{
    public HashSet<Market> Open { get; } = [];
    public Dictionary<Market, DateTimeOffset> LastClose { get; } = [];

    public bool IsOpen(Market market, DateTimeOffset nowUtc) => Open.Contains(market);

    public DateTimeOffset? LastCloseUtc(Market market, DateTimeOffset nowUtc) =>
        LastClose.TryGetValue(market, out var close) ? close : null;
}

public sealed class FakeViolationNotifier : IViolationNotifier
{
    public int Refreshes { get; private set; }

    public Task RefreshAsync(CancellationToken ct)
    {
        Refreshes++;
        return Task.CompletedTask;
    }
}
