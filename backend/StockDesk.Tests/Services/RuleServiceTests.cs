using StockDesk.Api.Dtos;
using StockDesk.Api.Models;
using StockDesk.Api.Services;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Services;

public class RuleServiceTests
{
    private static RuleRequestDto Max(decimal threshold = 10, string? symbol = null) =>
        new("MaxPosition", symbol, null, null, threshold);

    private static RuleRequestDto Group(string? kind = "Sector", string? value = "Tech", decimal threshold = 30) =>
        new("MaxGroup", null, kind, value, threshold);

    [Fact]
    public void A_valid_stock_rule_is_accepted_and_the_symbol_is_normalized()
    {
        var errors = RuleService.Validate(new RuleRequestDto("maxposition", " teva ", null, null, 10), out var rule);

        Assert.Empty(errors);
        Assert.Equal((RuleType.MaxPosition, "TEVA", 10m), (rule!.Type, rule.Symbol, rule.Threshold));
    }

    [Fact]
    public void A_stock_rule_without_a_symbol_applies_to_every_stock()
    {
        Assert.Empty(RuleService.Validate(new RuleRequestDto("Drawdown", "  ", null, null, 15), out var rule));
        Assert.Null(rule!.Symbol);
    }

    [Fact]
    public void A_valid_group_rule_is_accepted_and_a_currency_code_is_normalized()
    {
        Assert.Empty(RuleService.Validate(Group("country", "Israel"), out var country));
        Assert.Equal((GroupKind.Country, "Israel"), (country!.GroupKind, country.GroupValue));

        Assert.Empty(RuleService.Validate(Group("Currency", "usd"), out var currency));
        Assert.Equal("Usd", currency!.GroupValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100.01)]
    [InlineData(1000)]
    public void A_threshold_outside_zero_to_one_hundred_is_rejected(double threshold)
    {
        var errors = RuleService.Validate(Max((decimal)threshold), out var rule);

        Assert.Single(errors);
        Assert.Null(rule);
    }

    [Fact]
    public void A_threshold_of_exactly_one_hundred_is_accepted()
    {
        Assert.Empty(RuleService.Validate(Max(100), out _));
    }

    [Fact]
    public void A_threshold_with_too_many_decimals_is_rejected()
    {
        Assert.Single(RuleService.Validate(Max(10.12345m), out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Buy")]
    [InlineData("1")]
    [InlineData("99")]
    public void An_unknown_rule_type_is_rejected(string? type)
    {
        var errors = RuleService.Validate(new RuleRequestDto(type, null, null, null, 10), out var rule);

        Assert.Equal(["סוג הכלל לא מוכר"], errors);
        Assert.Null(rule);
    }

    [Theory]
    [InlineData("../etc", "הסימול אינו תקין")]
    [InlineData("TEVA;DROP", "הסימול אינו תקין")]
    [InlineData("טבע", "הסימול אינו תקין")]
    public void A_bad_symbol_is_rejected(string symbol, string message)
    {
        Assert.Equal([message], RuleService.Validate(Max(10, symbol), out _));
    }

    [Fact]
    public void A_group_rule_needs_a_kind_and_a_value_and_takes_no_symbol()
    {
        Assert.NotEmpty(RuleService.Validate(Group(kind: null), out _));
        Assert.NotEmpty(RuleService.Validate(Group(kind: "Planet"), out _));
        Assert.NotEmpty(RuleService.Validate(Group(kind: "1"), out _));
        Assert.NotEmpty(RuleService.Validate(Group(value: " "), out _));
        Assert.NotEmpty(RuleService.Validate(Group(value: new string('x', 101)), out _));
        Assert.NotEmpty(RuleService.Validate(Group("Currency", "Euro"), out _));
        Assert.NotEmpty(RuleService.Validate(new RuleRequestDto("MaxGroup", "TEVA", "Sector", "Tech", 10), out _));
    }

    [Fact]
    public void A_stock_rule_takes_no_group()
    {
        Assert.NotEmpty(RuleService.Validate(new RuleRequestDto("MaxPosition", null, "Sector", "Tech", 10), out _));
    }

    [Fact]
    public async Task Creating_a_rule_stores_it_and_re_evaluates()
    {
        using var h = new RuleTestHarness();
        var service = h.CreateRuleService();

        var result = await service.CreateAsync(Max(10, "teva"), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(("TEVA", 10m, true), (result.Rule!.Symbol, result.Rule.Threshold, result.Rule.Enabled));
        Assert.Equal(RuleTestHarness.Now, result.Rule.CreatedAt);
        Assert.Single(await service.ListAsync(CancellationToken.None));
        Assert.Equal(1, h.FakeNotifier.Refreshes);
    }

    [Fact]
    public async Task An_invalid_rule_is_not_stored_and_does_not_re_evaluate()
    {
        using var h = new RuleTestHarness();
        var service = h.CreateRuleService();

        var result = await service.CreateAsync(Max(0), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Errors);
        Assert.Empty(await service.ListAsync(CancellationToken.None));
        Assert.Equal(0, h.FakeNotifier.Refreshes);
    }

    [Fact]
    public async Task The_number_of_rules_is_capped()
    {
        using var h = new RuleTestHarness();
        h.Seed(rules: Enumerable.Range(0, RuleService.MaxRules).Select(_ => new Rule { Type = RuleType.MaxPosition, Threshold = 10 }));

        var result = await h.CreateRuleService().CreateAsync(Max(), CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Updating_changes_the_rule_and_re_evaluates()
    {
        using var h = new RuleTestHarness();
        var service = h.CreateRuleService();
        var created = (await service.CreateAsync(Max(10, "TEVA"), CancellationToken.None)).Rule!;

        var updated = await service.UpdateAsync(created.Id, new RuleRequestDto("Drawdown", null, null, null, 20, false), CancellationToken.None);

        Assert.True(updated.Succeeded);
        Assert.Equal(("Drawdown", null, 20m, false), (updated.Rule!.Type, updated.Rule.Symbol, updated.Rule.Threshold, updated.Rule.Enabled));
        Assert.Equal(created.CreatedAt, updated.Rule.CreatedAt);
        Assert.Equal(2, h.FakeNotifier.Refreshes);
    }

    [Fact]
    public async Task Updating_a_missing_rule_is_not_found()
    {
        using var h = new RuleTestHarness();

        var result = await h.CreateRuleService().UpdateAsync(999, Max(), CancellationToken.None);

        Assert.True(result.NotFound);
    }

    [Fact]
    public async Task Updating_with_invalid_data_keeps_the_old_rule()
    {
        using var h = new RuleTestHarness();
        var service = h.CreateRuleService();
        var created = (await service.CreateAsync(Max(10), CancellationToken.None)).Rule!;

        var result = await service.UpdateAsync(created.Id, Max(500), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(10m, Assert.Single(await service.ListAsync(CancellationToken.None)).Threshold);
    }

    [Fact]
    public async Task Deleting_removes_the_rule_and_re_evaluates_and_a_second_delete_is_not_found()
    {
        using var h = new RuleTestHarness();
        var service = h.CreateRuleService();
        var created = (await service.CreateAsync(Max(10), CancellationToken.None)).Rule!;

        Assert.True(await service.DeleteAsync(created.Id, CancellationToken.None));
        Assert.False(await service.DeleteAsync(created.Id, CancellationToken.None));

        Assert.Empty(await service.ListAsync(CancellationToken.None));
        Assert.Equal(2, h.FakeNotifier.Refreshes);
    }
}
