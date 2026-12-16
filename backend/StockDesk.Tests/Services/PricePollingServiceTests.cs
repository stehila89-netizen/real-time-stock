using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Providers;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Services;

public sealed class PricePollingServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);

    private readonly ServiceProvider _services;
    private readonly FakeMarketDataProvider _us = new(Market.Us);
    private readonly FakeMarketDataProvider _tase = new(Market.Tase);
    private readonly FakeCalendar _calendar = new();
    private readonly FakeHubContext _hub = new();
    private readonly FakeViolationNotifier _violations = new();
    private readonly ListLogger<PricePollingService> _log = new();
    private readonly MutableClock _clock = new(Now);

    public PricePollingServiceTests()
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<StockDeskDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddSingleton<IMarketDataProvider>(_us);
        services.AddSingleton<IMarketDataProvider>(_tase);
        _services = services.BuildServiceProvider();
    }

    private PricePollingService Poller(int intervalSeconds = 60, bool ignoreHours = false) => new(
        _services.GetRequiredService<IServiceScopeFactory>(), _calendar, _hub, _violations, _clock,
        Microsoft.Extensions.Options.Options.Create(new MarketDataOptions { PollIntervalSeconds = intervalSeconds, IgnoreMarketHours = ignoreHours }),
        _log);

    private void Hold(params (string Symbol, Market Market)[] held)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StockDeskDbContext>();
        foreach (var (symbol, market) in held)
            db.Positions.Add(new Position
            {
                Broker = Broker.Meitav, Symbol = symbol, Market = market, Quantity = 1,
                Currency = market == Market.Tase ? Currency.Ils : Currency.Usd,
            });
        db.SaveChanges();
    }

    private List<Quote> Stored()
    {
        using var scope = _services.CreateScope();
        return [.. scope.ServiceProvider.GetRequiredService<IQuoteRepository>().ListAsync(CancellationToken.None).Result];
    }

    [Fact]
    public async Task An_open_market_is_polled_every_cycle_and_quotes_are_stored()
    {
        Hold(("AAPL", Market.Us));
        _calendar.Open.Add(Market.Us);
        var poller = Poller();

        await poller.RunCycleAsync(CancellationToken.None);
        await poller.RunCycleAsync(CancellationToken.None);

        Assert.Equal(["AAPL", "AAPL"], _us.Calls);
        var quote = Assert.Single(Stored());
        Assert.Equal(("AAPL", 100m, false), (quote.Symbol, quote.Price, quote.IsStale));
    }

    [Fact]
    public async Task A_closed_market_gets_exactly_one_poll_after_the_close()
    {
        Hold(("TEVA", Market.Tase));
        _calendar.LastClose[Market.Tase] = Now.AddHours(-1);
        var poller = Poller();

        await poller.RunCycleAsync(CancellationToken.None);
        await poller.RunCycleAsync(CancellationToken.None);
        await poller.RunCycleAsync(CancellationToken.None);

        Assert.Single(_tase.Calls);
    }

    [Fact]
    public async Task A_new_close_triggers_one_more_poll()
    {
        Hold(("TEVA", Market.Tase));
        _calendar.LastClose[Market.Tase] = Now.AddHours(-20);
        var poller = Poller();
        await poller.RunCycleAsync(CancellationToken.None);

        _clock.Now = Now.AddHours(10);
        _calendar.LastClose[Market.Tase] = Now.AddHours(5);
        await poller.RunCycleAsync(CancellationToken.None);
        await poller.RunCycleAsync(CancellationToken.None);

        Assert.Equal(2, _tase.Calls.Count);
    }

    [Fact]
    public async Task A_market_with_no_known_close_that_is_not_open_is_never_polled()
    {
        Hold(("TEVA", Market.Tase));

        await Poller().RunCycleAsync(CancellationToken.None);

        Assert.Empty(_tase.Calls);
    }

    [Fact]
    public async Task Only_the_market_of_each_symbol_is_asked()
    {
        Hold(("AAPL", Market.Us), ("TEVA", Market.Tase));
        _calendar.Open.Add(Market.Us);
        _calendar.Open.Add(Market.Tase);

        await Poller().RunCycleAsync(CancellationToken.None);

        Assert.Equal(["AAPL"], _us.Calls);
        Assert.Equal(["TEVA"], _tase.Calls);
    }

    [Fact]
    public async Task A_provider_failure_keeps_the_last_quote_and_marks_it_stale()
    {
        Hold(("AAPL", Market.Us));
        _calendar.Open.Add(Market.Us);
        var poller = Poller();
        await poller.RunCycleAsync(CancellationToken.None);

        _us.Fail = true;
        _us.PriceFor = 999m;
        await poller.RunCycleAsync(CancellationToken.None);

        var quote = Assert.Single(Stored());
        Assert.Equal(100m, quote.Price);
        Assert.True(quote.IsStale);
    }

    [Fact]
    public async Task A_recovered_provider_clears_the_stale_flag()
    {
        Hold(("AAPL", Market.Us));
        _calendar.Open.Add(Market.Us);
        var poller = Poller();
        await poller.RunCycleAsync(CancellationToken.None);
        _us.Fail = true;
        await poller.RunCycleAsync(CancellationToken.None);
        _us.Fail = false;
        await poller.RunCycleAsync(CancellationToken.None);

        Assert.False(Assert.Single(Stored()).IsStale);
    }

    [Fact]
    public async Task A_failing_cycle_logs_one_warning_per_market_without_symbols()
    {
        Hold(("AAPL", Market.Us), ("MSFT", Market.Us), ("KO", Market.Us));
        _calendar.Open.Add(Market.Us);
        _us.Fail = true;

        await Poller().RunCycleAsync(CancellationToken.None);

        var warning = Assert.Single(_log.Messages, m => m.StartsWith("Warning"));
        Assert.DoesNotContain("AAPL", warning);
        Assert.Contains("3 of 3", warning);
    }

    [Fact]
    public async Task The_call_budget_limits_each_cycle_and_the_walk_continues_round_robin()
    {
        Hold(("A", Market.Us), ("B", Market.Us), ("C", Market.Us), ("D", Market.Us), ("E", Market.Us));
        _calendar.Open.Add(Market.Us);
        _us.MaxCallsPerMinute = 2;            // 60 s interval => 2 calls per cycle
        var poller = Poller(intervalSeconds: 60);

        await poller.RunCycleAsync(CancellationToken.None);
        await poller.RunCycleAsync(CancellationToken.None);
        await poller.RunCycleAsync(CancellationToken.None);
        await poller.RunCycleAsync(CancellationToken.None);

        Assert.Equal(["A", "B", "C", "D", "E", "A", "B", "C"], _us.Calls);
    }

    [Fact]
    public async Task A_rate_limited_provider_stops_the_cycle_early()
    {
        Hold(("A", Market.Us), ("B", Market.Us), ("C", Market.Us));
        _calendar.Open.Add(Market.Us);
        _us.FailRateLimited = true;

        await Poller().RunCycleAsync(CancellationToken.None);

        Assert.Single(_us.Calls);
    }

    [Fact]
    public async Task A_provider_that_is_not_configured_is_skipped()
    {
        Hold(("AAPL", Market.Us));
        _calendar.Open.Add(Market.Us);
        _us.IsConfigured = false;

        await Poller().RunCycleAsync(CancellationToken.None);

        Assert.Empty(_us.Calls);
        Assert.Empty(Stored());
    }

    [Fact]
    public async Task Fresh_quotes_are_announced_to_open_browsers()
    {
        Hold(("AAPL", Market.Us));
        _calendar.Open.Add(Market.Us);

        await Poller().RunCycleAsync(CancellationToken.None);

        Assert.Contains(PricePollingService.QuoteUpdatedEvent, _hub.Sent);
        Assert.Equal(1, _violations.Refreshes);
    }

    [Fact]
    public async Task Nothing_is_announced_when_nothing_changed()
    {
        Hold(("AAPL", Market.Us));

        await Poller().RunCycleAsync(CancellationToken.None);

        Assert.Empty(_hub.Sent);
        Assert.Equal(0, _violations.Refreshes);
    }

    [Fact]
    public async Task Ignoring_market_hours_polls_a_closed_market_every_cycle()
    {
        Hold(("TEVA", Market.Tase));
        var poller = Poller(ignoreHours: true);

        await poller.RunCycleAsync(CancellationToken.None);
        await poller.RunCycleAsync(CancellationToken.None);

        Assert.Equal(2, _tase.Calls.Count);
    }

    public void Dispose() => _services.Dispose();
}
