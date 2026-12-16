using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Services;

public class PortfolioServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private sealed class FakePositionRepository(params Position[] items) : IPositionRepository
    {
        public Task<IReadOnlyList<Position>> ListAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Position>>(items);

        public Task ReplaceForBrokersAsync(IReadOnlyCollection<Position> positions, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    private static PortfolioService Service(Position[] positions, Quote[] quotes, decimal fx = 0m) =>
        new(new FakePositionRepository(positions), new FakeQuoteRepository(quotes),
            Microsoft.Extensions.Options.Options.Create(new FxOptions { UsdIls = fx }), new MutableClock(Now));

    private static Position Teva(decimal quantity = 100) => new()
    {
        Symbol = "TEVA", Market = Market.Tase, Currency = Currency.Ils, Quantity = quantity, Sector = "Health", Country = "Israel",
    };

    private static Position Aapl(decimal quantity = 10) => new()
    {
        Symbol = "AAPL", Market = Market.Us, Currency = Currency.Usd, Quantity = quantity, Country = "United States",
    };

    private static Quote TevaQuote(bool stub = true, bool stale = false) => new()
    {
        Symbol = "TEVA", Market = Market.Tase, Currency = Currency.Ils, Price = 50m, PreviousClose = 48m,
        AsOf = Now.AddMinutes(-3), IsStub = stub, IsStale = stale,
    };

    private static Quote AaplQuote() => new()
    {
        Symbol = "AAPL", Market = Market.Us, Currency = Currency.Usd, Price = 200m, PreviousClose = 190m,
        AsOf = Now.AddMinutes(-20),
    };

    [Fact]
    public async Task Empty_portfolio_has_no_positions_totals_or_exposure()
    {
        var result = await Service([], []).GetAsync(CancellationToken.None);

        Assert.Equal(Now, result.AsOf);
        Assert.Equal(0, result.PositionCount);
        Assert.Empty(result.Totals);
        Assert.Null(result.TotalValueIls);
        Assert.Empty(result.Exposure.Stock);
        Assert.Empty(result.Exposure.Currency);
    }

    [Fact]
    public async Task Totals_pnl_and_exposure_match_the_hand_computed_fixture()
    {
        // TEVA: 100 x 50 = 5,000 ILS, day P&L 100 x (50-48) = 200 ILS.
        // AAPL: 10 x 200 = 2,000 USD, day P&L 10 x (200-190) = 100 USD; at 3.5 that is 7,000 / 350 ILS.
        var result = await Service([Teva(), Aapl()], [TevaQuote(), AaplQuote()], fx: 3.5m).GetAsync(CancellationToken.None);

        Assert.Equal(2, result.PositionCount);
        Assert.Equal(0, result.PositionsWithoutPrice);
        Assert.Equal(12_000m, result.TotalValueIls);
        Assert.Equal(550m, result.TotalDayPnlIls);
        Assert.Equal(3.5m, result.FxUsdIls);
        Assert.False(result.FxMissing);

        var ils = Assert.Single(result.Totals, t => t.Currency == "Ils");
        Assert.Equal((5_000m, 200m), (ils.Value, ils.DayPnl));
        var usd = Assert.Single(result.Totals, t => t.Currency == "Usd");
        Assert.Equal((2_000m, 100m), (usd.Value, usd.DayPnl));

        Assert.Equal(41.6667m, Assert.Single(result.Exposure.Stock, i => i.Key == "TEVA").Percent);
        Assert.Equal(58.3333m, Assert.Single(result.Exposure.Stock, i => i.Key == "AAPL").Percent);
        Assert.Equal(41.6667m, Assert.Single(result.Exposure.Currency, i => i.Key == "Ils").Percent);
        Assert.Equal(58.3333m, Assert.Single(result.Exposure.Currency, i => i.Key == "Usd").Percent);
        Assert.Equal(41.6667m, Assert.Single(result.Exposure.Sector, i => i.Key == "Health").Percent);
        Assert.Equal(58.3333m, Assert.Single(result.Exposure.Sector, i => i.Key == PortfolioService.UnknownKey).Percent);
        Assert.Equal(41.6667m, Assert.Single(result.Exposure.Country, i => i.Key == "Israel").Percent);
        Assert.Equal(58.3333m, Assert.Single(result.Exposure.Country, i => i.Key == "United States").Percent);
    }

    [Fact]
    public async Task Every_exposure_table_adds_up_to_one_hundred_percent()
    {
        var positions = new[]
        {
            Teva(33), Aapl(7),
            new Position { Symbol = "NICE", Market = Market.Tase, Currency = Currency.Ils, Quantity = 13, Sector = "Tech" },
            new Position { Symbol = "MSFT", Market = Market.Us, Currency = Currency.Usd, Quantity = 3, Country = "United States" },
        };
        var quotes = new[]
        {
            TevaQuote(), AaplQuote(),
            new Quote { Symbol = "NICE", Market = Market.Tase, Currency = Currency.Ils, Price = 812.5m, PreviousClose = 800m, AsOf = Now },
            new Quote { Symbol = "MSFT", Market = Market.Us, Currency = Currency.Usd, Price = 331.15m, PreviousClose = 330m, AsOf = Now },
        };

        var result = await Service(positions, quotes, fx: 3.61m).GetAsync(CancellationToken.None);

        foreach (var table in new[] { result.Exposure.Stock, result.Exposure.Sector, result.Exposure.Country, result.Exposure.Currency })
            Assert.InRange(table.Sum(i => i.Percent), 99.99m, 100.01m);
    }

    [Fact]
    public async Task Without_a_rate_mixed_currencies_show_per_currency_totals_and_a_missing_rate()
    {
        var result = await Service([Teva(), Aapl()], [TevaQuote(), AaplQuote()], fx: 0m).GetAsync(CancellationToken.None);

        Assert.True(result.FxMissing);
        Assert.Null(result.FxUsdIls);
        Assert.Null(result.TotalValueIls);
        Assert.Null(result.TotalDayPnlIls);
        Assert.Empty(result.Exposure.Stock);
        Assert.Equal(2, result.Totals.Count);
    }

    [Fact]
    public async Task Without_a_rate_an_ils_only_portfolio_still_has_combined_totals()
    {
        var result = await Service([Teva()], [TevaQuote()], fx: 0m).GetAsync(CancellationToken.None);

        Assert.False(result.FxMissing);
        Assert.Equal(5_000m, result.TotalValueIls);
        Assert.Equal(100m, Assert.Single(result.Exposure.Stock).Percent);
    }

    [Fact]
    public async Task Positions_without_a_quote_are_counted_and_left_out_of_totals()
    {
        var result = await Service([Teva(), Aapl()], [TevaQuote()], fx: 3.5m).GetAsync(CancellationToken.None);

        Assert.Equal(2, result.PositionCount);
        Assert.Equal(1, result.PositionsWithoutPrice);
        Assert.Equal(5_000m, result.TotalValueIls);
    }

    [Fact]
    public async Task Stub_and_stale_quotes_are_flagged_and_the_oldest_time_is_reported()
    {
        var result = await Service([Teva(), Aapl()], [TevaQuote(stub: true, stale: true), AaplQuote()], fx: 3.5m)
            .GetAsync(CancellationToken.None);

        Assert.True(result.HasStubQuotes);
        Assert.True(result.HasStaleQuotes);
        Assert.Equal(Now.AddMinutes(-20), result.OldestQuoteAsOf);
    }
}
