using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using StockDesk.Api.Hubs;
using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Providers;
using StockDesk.Api.Repositories;

namespace StockDesk.Api.Services;

/// <summary>
/// Background poller. Every interval it walks the symbols of each open market, round-robin within the
/// provider's call budget, stores the quotes and tells open browsers. Screens only ever read stored quotes.
/// </summary>
public class PricePollingService(
    IServiceScopeFactory scopeFactory,
    IMarketCalendarService calendar,
    IHubContext<LiveHub> hub,
    IViolationNotifier violations,
    TimeProvider clock,
    IOptions<MarketDataOptions> options,
    ILogger<PricePollingService> log) : BackgroundService
{
    public const string QuoteUpdatedEvent = "QuoteUpdated";

    private readonly Dictionary<Market, int> _cursor = [];
    private readonly Dictionary<Market, DateTimeOffset> _lastFullPass = [];
    private readonly HashSet<Market> _notConfiguredLogged = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.PollIntervalSeconds));
        using var timer = new PeriodicTimer(interval, clock);
        try
        {
            do
            {
                try
                {
                    await RunCycleAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // A failed cycle (for example the database is not migrated yet) must never stop the app.
                    log.LogWarning("Price polling cycle failed: {Error}", ex.GetType().Name);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    /// <summary>One polling pass over all markets. Public so tests can drive it with a fake clock and provider.</summary>
    public async Task RunCycleAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var positions = scope.ServiceProvider.GetRequiredService<IPositionRepository>();
        var quotes = scope.ServiceProvider.GetRequiredService<IQuoteRepository>();
        var providers = scope.ServiceProvider.GetServices<IMarketDataProvider>().ToList();

        var held = await positions.ListAsync(ct);
        var now = clock.GetUtcNow();
        var updated = 0;

        foreach (var provider in providers)
        {
            var market = provider.Market;
            if (!ShouldPoll(market, now))
                continue;

            if (!provider.IsConfigured)
            {
                if (_notConfiguredLogged.Add(market))
                    log.LogInformation("Market data for {Market} is not configured, skipping", market);
                continue;
            }

            var symbols = held.Where(p => p.Market == market).Select(p => p.Symbol).Distinct().Order().ToList();
            if (symbols.Count == 0)
            {
                _lastFullPass[market] = now;
                continue;
            }

            var batch = NextBatch(market, symbols, Budget(provider));
            var fresh = new List<Quote>();
            var failed = new List<string>();
            var rateLimited = false;

            foreach (var symbol in batch.Symbols)
            {
                try
                {
                    var quote = await provider.GetQuoteAsync(symbol, ct);
                    if (quote is not null)
                        fresh.Add(ToEntity(quote));
                }
                catch (MarketDataException ex)
                {
                    failed.Add(symbol);
                    if (ex.RateLimited)
                    {
                        rateLimited = true;
                        break;
                    }
                }
            }

            if (fresh.Count > 0)
                await quotes.UpsertAsync(fresh, ct);
            if (failed.Count > 0)
                await quotes.MarkStaleAsync(market, failed, ct);
            if (failed.Count > 0)
                log.LogWarning(
                    "Market data for {Market}: {Failed} of {Total} quotes failed this cycle{Limited}",
                    market, failed.Count, batch.Symbols.Count, rateLimited ? " (call budget reached)" : "");

            if (batch.CompletesPass)
                _lastFullPass[market] = now;
            updated += fresh.Count;
        }

        if (updated > 0)
        {
            await hub.Clients.All.SendAsync(QuoteUpdatedEvent, ct);
            await violations.RefreshAsync(ct);
        }
    }

    // Open market: always. Closed market: one full pass after the close, to capture the closing price.
    private bool ShouldPoll(Market market, DateTimeOffset now)
    {
        if (options.Value.IgnoreMarketHours || calendar.IsOpen(market, now))
            return true;
        var lastClose = calendar.LastCloseUtc(market, now);
        if (lastClose is null)
            return false;
        return !_lastFullPass.TryGetValue(market, out var last) || last < lastClose;
    }

    private int Budget(IMarketDataProvider provider)
    {
        if (provider.MaxCallsPerMinute is not { } perMinute)
            return int.MaxValue;
        var perCycle = perMinute * Math.Max(1, options.Value.PollIntervalSeconds) / 60;
        return Math.Max(1, perCycle);
    }

    private (List<string> Symbols, bool CompletesPass) NextBatch(Market market, List<string> symbols, int budget)
    {
        var start = _cursor.GetValueOrDefault(market) % symbols.Count;
        var take = Math.Min(budget, symbols.Count);
        var batch = Enumerable.Range(0, take).Select(i => symbols[(start + i) % symbols.Count]).ToList();
        var completes = start + take >= symbols.Count;
        _cursor[market] = (start + take) % symbols.Count;
        return (batch, completes);
    }

    private static Quote ToEntity(ProviderQuote quote) => new()
    {
        Symbol = quote.Symbol,
        Market = quote.Market,
        Price = quote.Price,
        PreviousClose = quote.PreviousClose,
        Currency = quote.Currency,
        AsOf = quote.AsOf,
        IsStub = quote.IsStub,
        IsStale = false,
    };
}
