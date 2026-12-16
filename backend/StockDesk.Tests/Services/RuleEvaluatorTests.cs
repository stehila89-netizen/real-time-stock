using StockDesk.Api.Models;
using StockDesk.Api.Services;
using StockDesk.Api.Services.Rules;

namespace StockDesk.Tests.Services;

public class RuleEvaluatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static Position Pos(string symbol, Market market, decimal quantity, decimal avg = 1m,
        string? sector = null, string? country = null, Broker broker = Broker.Meitav) => new()
    {
        Symbol = symbol, Market = market, Quantity = quantity, AvgBuyPrice = avg, Broker = broker, Sector = sector, Country = country,
        Currency = market == Market.Tase ? Currency.Ils : Currency.Usd,
    };

    private static Quote Quote(string symbol, Market market, decimal price, decimal previousClose = 0m, bool stub = false) => new()
    {
        Symbol = symbol, Market = market, Price = price, PreviousClose = previousClose, AsOf = Now, IsStub = stub,
        Currency = market == Market.Tase ? Currency.Ils : Currency.Usd,
    };

    private static PortfolioSnapshot Snap(Position[] positions, Quote[] quotes, decimal fx = 0m) =>
        PortfolioSnapshot.Build(positions, quotes, fx);

    private static Rule Rule(RuleType type, decimal threshold, string? symbol = null, GroupKind? kind = null, string? value = null) =>
        new() { Id = 1, Type = type, Threshold = threshold, Symbol = symbol, GroupKind = kind, GroupValue = value, Enabled = true };

    // TEVA is exactly 10% of the portfolio and NICE 90% (ILS only, no rate needed).
    private static PortfolioSnapshot TenNinety() => Snap(
        [Pos("TEVA", Market.Tase, 1, sector: "Health", country: "Israel"), Pos("NICE", Market.Tase, 1, sector: "Tech", country: "Israel")],
        [Quote("TEVA", Market.Tase, 100m), Quote("NICE", Market.Tase, 900m)]);

    // ---- MaxPosition ----

    [Theory]
    [InlineData(10.01, false)]   // above the actual 10%: fine
    [InlineData(10, false)]      // exactly at the limit: fine
    [InlineData(9.99, true)]     // below the limit: violation
    public void MaxPosition_one_stock_below_at_and_above_the_limit(double limit, bool violated)
    {
        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, (decimal)limit, "TEVA"), TenNinety());

        Assert.Null(result.NotCheckedReason);
        Assert.Equal(violated, result.Violations.Count == 1);
        if (violated)
        {
            Assert.Equal("TEVA", result.Violations[0].Subject);
            Assert.Equal(10m, result.Violations[0].Actual);
        }
    }

    [Fact]
    public void MaxPosition_without_a_symbol_reports_every_stock_over_the_limit()
    {
        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 50), TenNinety());

        var violation = Assert.Single(result.Violations);
        Assert.Equal(("NICE", 90m), (violation.Subject, violation.Actual));
    }

    [Fact]
    public void MaxPosition_without_a_symbol_reports_each_breaking_stock()
    {
        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 5), TenNinety());

        Assert.Equal(["NICE", "TEVA"], result.Violations.Select(v => v.Subject));
    }

    [Fact]
    public void MaxPosition_adds_the_same_stock_held_at_both_brokers()
    {
        var snapshot = Snap(
            [Pos("TEVA", Market.Tase, 1, broker: Broker.Meitav), Pos("TEVA", Market.Tase, 1, broker: Broker.Colmex), Pos("NICE", Market.Tase, 1)],
            [Quote("TEVA", Market.Tase, 100m), Quote("NICE", Market.Tase, 200m)]);

        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 40, "TEVA"), snapshot);

        Assert.Equal(50m, Assert.Single(result.Violations).Actual);
    }

    [Fact]
    public void MaxPosition_for_a_stock_that_is_not_held_is_not_checked()
    {
        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 10, "AAPL"), TenNinety());

        Assert.Equal(NotChecked.SymbolNotHeld, result.NotCheckedReason);
    }

    [Fact]
    public void MaxPosition_for_a_stock_without_a_price_is_not_checked()
    {
        var snapshot = Snap([Pos("TEVA", Market.Tase, 1), Pos("NICE", Market.Tase, 1)], [Quote("NICE", Market.Tase, 900m)]);

        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 10, "TEVA"), snapshot);

        Assert.Equal(NotChecked.NoPrices, result.NotCheckedReason);
    }

    [Fact]
    public void MaxPosition_with_dollar_holdings_and_no_rate_is_not_checked_never_fine()
    {
        var snapshot = Snap(
            [Pos("TEVA", Market.Tase, 1), Pos("AAPL", Market.Us, 1)],
            [Quote("TEVA", Market.Tase, 100m), Quote("AAPL", Market.Us, 200m)], fx: 0m);

        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 10), snapshot);

        Assert.Equal(NotChecked.FxMissing, result.NotCheckedReason);
    }

    [Fact]
    public void MaxPosition_converts_dollars_with_the_manual_rate()
    {
        var snapshot = Snap(
            [Pos("TEVA", Market.Tase, 1), Pos("AAPL", Market.Us, 1)],
            [Quote("TEVA", Market.Tase, 100m), Quote("AAPL", Market.Us, 100m)], fx: 3m);

        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 70, "AAPL"), snapshot);

        Assert.Equal(75m, Assert.Single(result.Violations).Actual);
    }

    [Fact]
    public void MaxPosition_with_nothing_priced_is_not_checked()
    {
        var snapshot = Snap([Pos("TEVA", Market.Tase, 1)], []);

        Assert.Equal(NotChecked.NoPrices, new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 10), snapshot).NotCheckedReason);
    }

    [Fact]
    public void A_demo_quote_marks_the_violation_as_demo()
    {
        var snapshot = Snap([Pos("TEVA", Market.Tase, 1)], [Quote("TEVA", Market.Tase, 100m, stub: true)]);

        var result = new MaxPositionEvaluator().Evaluate(Rule(RuleType.MaxPosition, 50), snapshot);

        Assert.True(Assert.Single(result.Violations).IsStub);
    }

    // ---- MaxGroup ----

    [Theory]
    [InlineData(90.01, false)]
    [InlineData(90, false)]
    [InlineData(89.99, true)]
    public void MaxGroup_sector_below_at_and_above_the_limit(double limit, bool violated)
    {
        var result = new MaxGroupEvaluator().Evaluate(Rule(RuleType.MaxGroup, (decimal)limit, kind: GroupKind.Sector, value: "Tech"), TenNinety());

        Assert.Null(result.NotCheckedReason);
        Assert.Equal(violated, result.Violations.Count == 1);
        if (violated)
            Assert.Equal(("Tech", 90m), (result.Violations[0].Subject, result.Violations[0].Actual));
    }

    [Fact]
    public void MaxGroup_country_matches_ignoring_case()
    {
        var result = new MaxGroupEvaluator().Evaluate(Rule(RuleType.MaxGroup, 50, kind: GroupKind.Country, value: "israel"), TenNinety());

        Assert.Equal(100m, Assert.Single(result.Violations).Actual);
    }

    [Fact]
    public void MaxGroup_currency_uses_the_rate_to_compare_dollars_and_shekels()
    {
        var snapshot = Snap(
            [Pos("TEVA", Market.Tase, 1), Pos("AAPL", Market.Us, 1)],
            [Quote("TEVA", Market.Tase, 100m), Quote("AAPL", Market.Us, 100m)], fx: 3m);

        var result = new MaxGroupEvaluator().Evaluate(Rule(RuleType.MaxGroup, 70, kind: GroupKind.Currency, value: "Usd"), snapshot);

        var violation = Assert.Single(result.Violations);
        Assert.Equal(("Usd", 75m), (violation.Subject, violation.Actual));
    }

    [Fact]
    public void MaxGroup_with_no_positions_in_the_group_is_not_checked_not_fine()
    {
        var result = new MaxGroupEvaluator().Evaluate(Rule(RuleType.MaxGroup, 10, kind: GroupKind.Sector, value: "Tehcnology"), TenNinety());

        Assert.Equal(NotChecked.GroupEmpty, result.NotCheckedReason);
    }

    [Fact]
    public void MaxGroup_with_a_group_that_has_no_prices_is_not_checked()
    {
        var snapshot = Snap(
            [Pos("TEVA", Market.Tase, 1, sector: "Health"), Pos("NICE", Market.Tase, 1, sector: "Tech")],
            [Quote("NICE", Market.Tase, 900m)]);

        var result = new MaxGroupEvaluator().Evaluate(Rule(RuleType.MaxGroup, 10, kind: GroupKind.Sector, value: "Health"), snapshot);

        Assert.Equal(NotChecked.NoPrices, result.NotCheckedReason);
    }

    [Fact]
    public void MaxGroup_with_dollar_holdings_and_no_rate_is_not_checked()
    {
        var snapshot = Snap(
            [Pos("TEVA", Market.Tase, 1, sector: "Health"), Pos("AAPL", Market.Us, 1, sector: "Tech")],
            [Quote("TEVA", Market.Tase, 100m), Quote("AAPL", Market.Us, 100m)]);

        var result = new MaxGroupEvaluator().Evaluate(Rule(RuleType.MaxGroup, 10, kind: GroupKind.Sector, value: "Health"), snapshot);

        Assert.Equal(NotChecked.FxMissing, result.NotCheckedReason);
    }

    // ---- Drawdown ----

    // Meitav: 10 @ 100, Colmex: 30 @ 60 => weighted average buy price 70. A price of 56 is 20% below it.
    private static PortfolioSnapshot TwoBrokers(decimal price) => Snap(
        [Pos("TEVA", Market.Tase, 10, avg: 100m, broker: Broker.Meitav), Pos("TEVA", Market.Tase, 30, avg: 60m, broker: Broker.Colmex)],
        [Quote("TEVA", Market.Tase, price)]);

    [Theory]
    [InlineData(19.99, true)]    // the drop is more than the limit
    [InlineData(20, true)]       // exactly -20%: a violation (a drop "of X% or more")
    [InlineData(20.01, false)]   // the drop is smaller than the limit
    public void Drawdown_below_at_and_above_the_limit(double limit, bool violated)
    {
        var result = new DrawdownEvaluator().Evaluate(Rule(RuleType.Drawdown, (decimal)limit, "TEVA"), TwoBrokers(56m));

        Assert.Null(result.NotCheckedReason);
        Assert.Equal(violated, result.Violations.Count == 1);
        if (violated)
            Assert.Equal(-20m, result.Violations[0].Actual);
    }

    [Fact]
    public void Drawdown_uses_the_quantity_weighted_average_across_both_brokers()
    {
        // With only the Meitav price (100) the drop would be 44%; the weighted average (70) gives 20%.
        var result = new DrawdownEvaluator().Evaluate(Rule(RuleType.Drawdown, 30, "TEVA"), TwoBrokers(56m));

        Assert.Empty(result.Violations);
    }

    [Fact]
    public void Drawdown_does_not_need_the_exchange_rate()
    {
        var snapshot = Snap([Pos("AAPL", Market.Us, 1, avg: 100m)], [Quote("AAPL", Market.Us, 80m)], fx: 0m);

        var result = new DrawdownEvaluator().Evaluate(Rule(RuleType.Drawdown, 10), snapshot);

        Assert.Equal(-20m, Assert.Single(result.Violations).Actual);
    }

    [Fact]
    public void Drawdown_gain_is_never_a_violation()
    {
        var result = new DrawdownEvaluator().Evaluate(Rule(RuleType.Drawdown, 1), TwoBrokers(90m));

        Assert.Empty(result.Violations);
    }

    [Fact]
    public void Drawdown_for_a_stock_not_held_is_not_checked()
    {
        Assert.Equal(NotChecked.SymbolNotHeld, new DrawdownEvaluator().Evaluate(Rule(RuleType.Drawdown, 10, "NOPE"), TwoBrokers(56m)).NotCheckedReason);
    }

    // ---- DailyChange ----

    [Theory]
    [InlineData(4.99, true)]
    [InlineData(5, true)]        // exactly -5%: a violation
    [InlineData(5.01, false)]
    public void DailyChange_below_at_and_above_the_limit(double limit, bool violated)
    {
        var snapshot = Snap([Pos("TEVA", Market.Tase, 1)], [Quote("TEVA", Market.Tase, 95m, previousClose: 100m)]);

        var result = new DailyChangeEvaluator().Evaluate(Rule(RuleType.DailyChange, (decimal)limit, "TEVA"), snapshot);

        Assert.Equal(violated, result.Violations.Count == 1);
        if (violated)
            Assert.Equal(-5m, result.Violations[0].Actual);
    }

    [Fact]
    public void DailyChange_without_a_symbol_checks_every_stock()
    {
        var snapshot = Snap(
            [Pos("TEVA", Market.Tase, 1), Pos("NICE", Market.Tase, 1), Pos("ESLT", Market.Tase, 1)],
            [Quote("TEVA", Market.Tase, 90m, 100m), Quote("NICE", Market.Tase, 99m, 100m), Quote("ESLT", Market.Tase, 80m, 100m)]);

        var result = new DailyChangeEvaluator().Evaluate(Rule(RuleType.DailyChange, 5), snapshot);

        Assert.Equal(["ESLT", "TEVA"], result.Violations.Select(v => v.Subject));
    }

    [Fact]
    public void DailyChange_skips_a_quote_without_a_previous_close()
    {
        var snapshot = Snap([Pos("TEVA", Market.Tase, 1)], [Quote("TEVA", Market.Tase, 1m, previousClose: 0m)]);

        Assert.Empty(new DailyChangeEvaluator().Evaluate(Rule(RuleType.DailyChange, 5), snapshot).Violations);
    }

    [Fact]
    public void DailyChange_a_rise_is_never_a_violation()
    {
        var snapshot = Snap([Pos("TEVA", Market.Tase, 1)], [Quote("TEVA", Market.Tase, 120m, previousClose: 100m)]);

        Assert.Empty(new DailyChangeEvaluator().Evaluate(Rule(RuleType.DailyChange, 5), snapshot).Violations);
    }

    [Fact]
    public void DailyChange_works_on_demo_quotes_and_flags_them()
    {
        var snapshot = Snap([Pos("TEVA", Market.Tase, 1)], [Quote("TEVA", Market.Tase, 90m, 100m, stub: true)]);

        Assert.True(Assert.Single(new DailyChangeEvaluator().Evaluate(Rule(RuleType.DailyChange, 5), snapshot).Violations).IsStub);
    }
}
