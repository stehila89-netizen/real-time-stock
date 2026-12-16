using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Models;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Services;

public class ImportServiceTests
{
    private const string PositionHeader = "broker,symbol,market,quantity,avg_buy_price,currency,sector,country\n";

    [Fact]
    public async Task Importing_the_positions_sample_stores_exactly_its_rows()
    {
        using var h = new ImportTestHarness();

        var result = await h.Import("generic-positions.csv", SampleFiles.Open("generic-positions.csv"));

        Assert.Empty(result.Errors);
        Assert.Equal("Positions", result.Kind);
        Assert.Equal(6, result.PositionsImported);
        var stored = await h.Db.Positions.AsNoTracking().OrderBy(p => p.Symbol).ToListAsync();
        Assert.Equal(["AAPL", "ESLT", "MSFT", "NICE", "TEVA", "XOM"], stored.Select(p => p.Symbol).ToArray());
        Assert.All(stored, p => Assert.True(p.UpdatedAt > DateTimeOffset.UtcNow.AddMinutes(-1)));
    }

    [Fact]
    public async Task Importing_the_same_file_twice_leaves_the_same_rows_without_duplicates()
    {
        using var h = new ImportTestHarness();

        await h.Import("generic-positions.csv", SampleFiles.Open("generic-positions.csv"));
        var second = await h.Import("generic-positions.csv", SampleFiles.Open("generic-positions.csv"));

        Assert.Equal(6, second.PositionsImported);
        Assert.Equal(6, await h.Db.Positions.CountAsync());
    }

    [Fact]
    public async Task A_positions_import_replaces_only_the_brokers_in_the_file()
    {
        using var h = new ImportTestHarness();
        await h.Import("generic-positions.csv", SampleFiles.Open("generic-positions.csv"));

        var meitavOnly = PositionHeader + "Meitav,TEVA,Tase,7,50,Ils,,\n";
        var result = await h.Import("meitav.csv", SampleFiles.FromText(meitavOnly));

        Assert.Equal(1, result.PositionsImported);
        var stored = await h.Db.Positions.AsNoTracking().ToListAsync();
        var meitav = Assert.Single(stored, p => p.Broker == Broker.Meitav);
        Assert.Equal(7m, meitav.Quantity);
        Assert.Equal(3, stored.Count(p => p.Broker == Broker.Colmex));
    }

    [Fact]
    public async Task Changed_values_in_a_reimport_win_and_removed_positions_disappear()
    {
        using var h = new ImportTestHarness();
        await h.Import("a.csv", SampleFiles.FromText(PositionHeader + "Meitav,TEVA,Tase,10,5,Ils,,\nMeitav,NICE,Tase,1,1,Ils,,\n"));

        await h.Import("b.csv", SampleFiles.FromText(PositionHeader + "Meitav,TEVA,Tase,12,6,Ils,,\n"));

        var stored = await h.Db.Positions.AsNoTracking().ToListAsync();
        var teva = Assert.Single(stored);
        Assert.Equal(12m, teva.Quantity);
        Assert.Equal(6m, teva.AvgBuyPrice);
    }

    [Fact]
    public async Task Trades_are_imported_once_and_skipped_the_second_time()
    {
        using var h = new ImportTestHarness();

        var first = await h.Import("generic-trades.csv", SampleFiles.Open("generic-trades.csv"));
        var second = await h.Import("generic-trades.csv", SampleFiles.Open("generic-trades.csv"));

        Assert.Equal(6, first.TradesImported);
        Assert.Equal(0, first.TradesSkipped);
        Assert.Equal(0, second.TradesImported);
        Assert.Equal(6, second.TradesSkipped);
        Assert.Equal(6, await h.Db.Trades.CountAsync());
    }

    [Fact]
    public async Task A_trades_import_does_not_touch_positions()
    {
        using var h = new ImportTestHarness();
        await h.Import("generic-positions.csv", SampleFiles.Open("generic-positions.csv"));

        await h.Import("generic-trades.csv", SampleFiles.Open("generic-trades.csv"));

        Assert.Equal(6, await h.Db.Positions.CountAsync());
    }

    [Fact]
    public async Task A_file_with_any_error_changes_nothing()
    {
        using var h = new ImportTestHarness();
        await h.Import("generic-positions.csv", SampleFiles.Open("generic-positions.csv"));
        var before = await h.Db.Positions.AsNoTracking().OrderBy(p => p.Id).Select(p => new { p.Id, p.Symbol, p.Quantity }).ToListAsync();

        var result = await h.Import("generic-positions-invalid.csv", SampleFiles.Open("generic-positions-invalid.csv"));

        Assert.Equal(8, result.Errors.Count);
        Assert.Equal(0, result.PositionsImported);
        var after = await h.Db.Positions.AsNoTracking().OrderBy(p => p.Id).Select(p => new { p.Id, p.Symbol, p.Quantity }).ToListAsync();
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task One_bad_row_among_good_rows_still_imports_nothing()
    {
        using var h = new ImportTestHarness();

        var result = await h.Import("x.csv", SampleFiles.FromText(PositionHeader + "Meitav,TEVA,Tase,10,5,Ils,,\nMeitav,NICE,Tase,oops,1,Ils,,\n"));

        Assert.Single(result.Errors);
        Assert.Equal(0, await h.Db.Positions.CountAsync());
    }

    [Fact]
    public async Task Portfolio_changed_is_sent_after_a_successful_import_only()
    {
        using var h = new ImportTestHarness();

        await h.Import("generic-positions-invalid.csv", SampleFiles.Open("generic-positions-invalid.csv"));
        Assert.Empty(h.Hub.Sent);

        await h.Import("generic-positions.csv", SampleFiles.Open("generic-positions.csv"));
        Assert.Equal(["PortfolioChanged"], h.Hub.Sent.ToArray());
    }

    [Fact]
    public async Task An_unsupported_file_is_reported_not_thrown()
    {
        using var h = new ImportTestHarness();

        var excel = await h.Import("positions.xlsx", SampleFiles.FromText("PK binary"));
        var unknown = await h.Import("notes.csv", SampleFiles.FromText("a,b\n1,2\n"));

        Assert.Single(excel.Errors);
        Assert.Contains("לא נתמך", excel.Errors[0].Message);
        Assert.Single(unknown.Errors);
        Assert.Equal(0, await h.Db.Positions.CountAsync());
    }

    [Fact]
    public async Task Logs_contain_counts_only_never_symbols_values_or_file_names()
    {
        using var h = new ImportTestHarness();

        await h.Import("secret-portfolio-name.csv", SampleFiles.Open("generic-positions.csv"));
        await h.Import("secret-invalid-name.csv", SampleFiles.Open("generic-positions-invalid.csv"));

        var all = string.Join("\n", h.Log.Messages);
        Assert.NotEmpty(h.Log.Messages);
        Assert.DoesNotContain("TEVA", all);
        Assert.DoesNotContain("AAPL", all);
        Assert.DoesNotContain("48.35", all);
        Assert.DoesNotContain("secret", all);
        Assert.DoesNotContain("בריאות", all);
    }

    [Fact]
    public async Task Requesting_the_generic_csv_format_explicitly_works()
    {
        using var h = new ImportTestHarness();

        var result = await h.Import("generic-positions.csv", SampleFiles.Open("generic-positions.csv"), StockDesk.Api.Parsers.ImportFormat.GenericCsv);

        Assert.Empty(result.Errors);
    }
}
