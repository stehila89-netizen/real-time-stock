using StockDesk.Api.Models;
using StockDesk.Api.Services;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Services;

public class ViolationNotifierTests
{
    private static readonly DateTimeOffset Now = RuleTestHarness.Now;

    private static RuleTestHarness Violating()
    {
        var h = new RuleTestHarness();
        h.Seed(
            [new Position { Symbol = "TEVA", Market = Market.Tase, Quantity = 1, Currency = Currency.Ils, Broker = Broker.Meitav }],
            [new Quote { Symbol = "TEVA", Market = Market.Tase, Price = 100m, PreviousClose = 100m, Currency = Currency.Ils, AsOf = Now }],
            [new Rule { Type = RuleType.DailyChange, Threshold = 5, Symbol = "TEVA", Enabled = true }]);
        return h;
    }

    private static int Count(RuleTestHarness h, string name) => h.Hub.Sent.Count(s => s == name);

    [Fact]
    public async Task A_new_violation_is_raised_once()
    {
        using var h = Violating();
        h.SetPrice("TEVA", 90m);

        await h.Notifier.RefreshAsync(CancellationToken.None);
        await h.Notifier.RefreshAsync(CancellationToken.None);
        await h.Notifier.RefreshAsync(CancellationToken.None);

        Assert.Equal(1, Count(h, ViolationNotifier.RaisedEvent));
        Assert.Equal(0, Count(h, ViolationNotifier.ClearedEvent));
    }

    [Fact]
    public async Task A_violation_that_disappears_is_cleared_once()
    {
        using var h = Violating();
        h.SetPrice("TEVA", 90m);
        await h.Notifier.RefreshAsync(CancellationToken.None);

        h.SetPrice("TEVA", 99m);
        await h.Notifier.RefreshAsync(CancellationToken.None);
        await h.Notifier.RefreshAsync(CancellationToken.None);

        Assert.Equal(1, Count(h, ViolationNotifier.RaisedEvent));
        Assert.Equal(1, Count(h, ViolationNotifier.ClearedEvent));
    }

    [Fact]
    public async Task Nothing_is_sent_when_nothing_changed()
    {
        using var h = Violating();

        await h.Notifier.RefreshAsync(CancellationToken.None);
        await h.Notifier.RefreshAsync(CancellationToken.None);

        Assert.Empty(h.Hub.Sent);
    }

    [Fact]
    public async Task A_changed_value_of_the_same_violation_is_not_a_new_event()
    {
        using var h = Violating();
        h.SetPrice("TEVA", 90m);
        await h.Notifier.RefreshAsync(CancellationToken.None);

        h.SetPrice("TEVA", 80m);
        await h.Notifier.RefreshAsync(CancellationToken.None);

        Assert.Equal(1, Count(h, ViolationNotifier.RaisedEvent));
        Assert.Equal(0, Count(h, ViolationNotifier.ClearedEvent));
    }

    [Fact]
    public async Task A_failure_while_evaluating_never_escapes_and_logs_only_the_error_type()
    {
        var h = new RuleTestHarness();
        h.Dispose();   // the service provider is gone, so evaluating fails

        await h.Notifier.RefreshAsync(CancellationToken.None);

        var line = Assert.Single(h.NotifierLog.Messages);
        Assert.StartsWith("Warning: Rule re-evaluation failed:", line);
        Assert.DoesNotContain("TEVA", line);
    }
}
