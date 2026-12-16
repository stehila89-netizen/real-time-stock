using Microsoft.Extensions.DependencyInjection;
using StockDesk.Api.Models;
using StockDesk.Api.Services;
using StockDesk.Api.Services.Rules;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Services;

public class RuleEvaluationServiceTests
{
    private static readonly DateTimeOffset Now = RuleTestHarness.Now;

    private static Position Pos(string symbol, decimal quantity = 1m, string? sector = null) => new()
    {
        Symbol = symbol, Market = Market.Tase, Quantity = quantity, AvgBuyPrice = 1m, Broker = Broker.Meitav, Currency = Currency.Ils, Sector = sector,
    };

    private static Quote Quote(string symbol, decimal price, decimal previousClose = 0m) => new()
    {
        Symbol = symbol, Market = Market.Tase, Price = price, PreviousClose = previousClose, Currency = Currency.Ils, AsOf = Now,
    };

    [Fact]
    public async Task A_portfolio_that_breaks_max_ten_percent_names_the_stock_its_percent_and_the_limit()
    {
        using var h = new RuleTestHarness();
        // TEVA 300 of 1,000 = 30%.
        h.Seed(
            [Pos("TEVA"), Pos("NICE")],
            [Quote("TEVA", 300m), Quote("NICE", 700m)],
            [new Rule { Type = RuleType.MaxPosition, Threshold = 10, Enabled = true }]);

        var result = await h.Evaluate();

        Assert.Equal(2, result.Violations.Count);
        var teva = Assert.Single(result.Violations, v => v.Subject == "TEVA");
        Assert.Equal((30m, 10m, "MaxPosition"), (teva.Actual, teva.Limit, teva.RuleType));
        Assert.Empty(result.NotChecked);
    }

    [Fact]
    public async Task A_disabled_rule_produces_nothing_at_all()
    {
        using var h = new RuleTestHarness();
        h.Seed([Pos("TEVA")], [Quote("TEVA", 100m)], [new Rule { Type = RuleType.MaxPosition, Threshold = 10, Enabled = false }]);

        var result = await h.Evaluate();

        Assert.Empty(result.Violations);
        Assert.Empty(result.NotChecked);
    }

    [Fact]
    public async Task A_rule_that_cannot_be_checked_is_listed_with_its_reason()
    {
        using var h = new RuleTestHarness();
        h.Seed([Pos("TEVA")], [], [new Rule { Type = RuleType.DailyChange, Threshold = 5, Enabled = true }]);

        var result = await h.Evaluate();

        Assert.Empty(result.Violations);
        var skipped = Assert.Single(result.NotChecked);
        Assert.Equal(NotChecked.NoPrices, skipped.Reason);
    }

    [Fact]
    public async Task Positions_left_out_for_lack_of_a_price_are_counted()
    {
        using var h = new RuleTestHarness();
        h.Seed([Pos("TEVA"), Pos("NICE"), Pos("ESLT")], [Quote("TEVA", 100m)]);

        Assert.Equal(2, (await h.Evaluate()).PositionsWithoutPrice);
    }

    [Fact]
    public async Task The_rule_percent_equals_the_dashboard_exposure_percent()
    {
        using var h = new RuleTestHarness();
        h.Seed(
            [Pos("TEVA", 33), Pos("NICE", 13), Pos("ESLT", 7)],
            [Quote("TEVA", 50m), Quote("NICE", 812.5m), Quote("ESLT", 1450m)],
            [new Rule { Type = RuleType.MaxPosition, Threshold = 1, Enabled = true }]);

        var violations = (await h.Evaluate()).Violations;
        var portfolio = await h.Run(sp => new PortfolioService(
            sp.GetRequiredService<StockDesk.Api.Repositories.IPositionRepository>(),
            sp.GetRequiredService<StockDesk.Api.Repositories.IQuoteRepository>(),
            Microsoft.Extensions.Options.Options.Create(new StockDesk.Api.Options.FxOptions()),
            new MutableClock(Now)).GetAsync(CancellationToken.None));

        Assert.Equal(3, violations.Count);
        foreach (var violation in violations)
            Assert.Equal(Math.Round(violation.Actual, 4), portfolio.Exposure.Stock.Single(e => e.Key == violation.Subject).Percent);
    }

    [Fact]
    public async Task The_snapshot_totals_match_the_portfolio_service_totals()
    {
        using var h = new RuleTestHarness(usdIls: 3.5m);
        h.Seed(
            [Pos("TEVA", 100), new Position { Symbol = "AAPL", Market = Market.Us, Quantity = 10, AvgBuyPrice = 1m, Broker = Broker.Colmex, Currency = Currency.Usd }],
            [Quote("TEVA", 50m, 48m), new Quote { Symbol = "AAPL", Market = Market.Us, Price = 200m, PreviousClose = 190m, Currency = Currency.Usd, AsOf = Now }]);

        var portfolio = await h.Run(sp => new PortfolioService(
            sp.GetRequiredService<StockDesk.Api.Repositories.IPositionRepository>(),
            sp.GetRequiredService<StockDesk.Api.Repositories.IQuoteRepository>(),
            Microsoft.Extensions.Options.Options.Create(new StockDesk.Api.Options.FxOptions { UsdIls = 3.5m }),
            new MutableClock(Now)).GetAsync(CancellationToken.None));

        Assert.Equal(12_000m, portfolio.TotalValueIls);
        Assert.Equal(550m, portfolio.TotalDayPnlIls);
    }
}
