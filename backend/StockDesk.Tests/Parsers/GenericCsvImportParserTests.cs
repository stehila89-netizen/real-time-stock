using System.Text;
using StockDesk.Api.Models;
using StockDesk.Api.Parsers;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Parsers;

public class GenericCsvImportParserTests
{
    private readonly GenericCsvImportParser _parser = new();

    private Task<ParseResult> Parse(string name) => _parser.ParseAsync(SampleFiles.Open(name), CancellationToken.None);

    private Task<ParseResult> ParseText(string text) => _parser.ParseAsync(SampleFiles.FromText(text), CancellationToken.None);

    private const string PositionHeader = "broker,symbol,market,quantity,avg_buy_price,currency,sector,country\n";
    private const string TradeHeader = "broker,symbol,market,side,quantity,price,currency,executed_at,external_id\n";

    [Fact]
    public async Task Demo_files_for_manual_upload_are_valid()
    {
        var positions = await Parse("demo-positions.csv");
        Assert.Empty(positions.Errors);
        Assert.Equal(6, positions.Positions.Count);

        var trades = await Parse("demo-trades.csv");
        Assert.Empty(trades.Errors);
        Assert.Equal(5, trades.Trades.Count);
    }

    [Fact]
    public async Task Positions_sample_parses_to_the_expected_rows()
    {
        var result = await Parse("generic-positions.csv");

        Assert.Empty(result.Errors);
        Assert.Equal(ImportKind.Positions, result.Kind);
        Assert.Equal(6, result.Positions.Count);
        var teva = Assert.Single(result.Positions, p => p.Symbol == "TEVA");
        Assert.Equal(Broker.Meitav, teva.Broker);
        Assert.Equal(Market.Tase, teva.Market);
        Assert.Equal(120m, teva.Quantity);
        Assert.Equal(48.35m, teva.AvgBuyPrice);
        Assert.Equal(Currency.Ils, teva.Currency);
        Assert.Equal("בריאות", teva.Sector);
        var eslt = Assert.Single(result.Positions, p => p.Symbol == "ESLT");
        Assert.Null(eslt.Sector);
        Assert.Null(eslt.Country);
        var xom = Assert.Single(result.Positions, p => p.Symbol == "XOM");
        Assert.Equal(40.5m, xom.Quantity);
        Assert.Equal(Broker.Colmex, xom.Broker);
    }

    [Fact]
    public async Task Trades_sample_parses_to_the_expected_rows()
    {
        var result = await Parse("generic-trades.csv");

        Assert.Empty(result.Errors);
        Assert.Equal(ImportKind.Trades, result.Kind);
        Assert.Equal(6, result.Trades.Count);
        var sell = Assert.Single(result.Trades, t => t.ExternalId == "MT-1003");
        Assert.Equal(TradeSide.Sell, sell.Side);
        Assert.Equal(4m, sell.Quantity);
        Assert.Equal(1500m, sell.Price);
        Assert.Equal(TimeSpan.FromHours(3), sell.ExecutedAt.Offset);
        Assert.Equal(new DateTimeOffset(2026, 9, 1, 8, 0, 0, TimeSpan.Zero), sell.ExecutedAt.ToUniversalTime());
    }

    [Fact]
    public async Task Invalid_sample_reports_every_problem_with_its_line_and_returns_no_rows()
    {
        var result = await Parse("generic-positions-invalid.csv");

        Assert.Empty(result.Positions);
        Assert.Equal(8, result.Errors.Count);
        Assert.Equal([3, 4, 5, 6, 7, 8, 9, 10], result.Errors.Select(e => e.Line).ToArray());
        Assert.Contains("סימול", result.Errors.Single(e => e.Line == 3).Message);
        Assert.Contains("ברוקר", result.Errors.Single(e => e.Line == 4).Message);
        Assert.Contains("מספר", result.Errors.Single(e => e.Line == 5).Message);
        Assert.Contains("גדולה מ-0", result.Errors.Single(e => e.Line == 6).Message);
        Assert.Contains("אינם תואמים", result.Errors.Single(e => e.Line == 7).Message);
        Assert.Contains("שורה כפולה", result.Errors.Single(e => e.Line == 8).Message);
        Assert.Contains("שוק", result.Errors.Single(e => e.Line == 9).Message);
        Assert.Contains("שלילי", result.Errors.Single(e => e.Line == 10).Message);
    }

    [Fact]
    public async Task Duplicate_error_points_to_the_first_line()
    {
        var result = await Parse("generic-positions-invalid.csv");
        Assert.Contains("בשורה 2", result.Errors.Single(e => e.Line == 8).Message);
    }

    [Fact]
    public async Task Empty_file_is_an_error()
    {
        var result = await ParseText("");
        Assert.Equal(1, Assert.Single(result.Errors).Line);
    }

    [Fact]
    public async Task Header_only_file_is_an_error()
    {
        var result = await ParseText(PositionHeader);
        Assert.Contains("שורות נתונים", Assert.Single(result.Errors).Message);
    }

    [Fact]
    public async Task Unknown_header_is_an_error_on_line_1()
    {
        var result = await ParseText("name,value\nx,1\n");
        var error = Assert.Single(result.Errors);
        Assert.Equal(1, error.Line);
        Assert.Contains("כותרת", error.Message);
    }

    [Fact]
    public async Task Missing_required_column_is_named()
    {
        var result = await ParseText("broker,symbol,market,quantity,avg_buy_price\nMeitav,TEVA,Tase,1,2\n");
        var error = Assert.Single(result.Errors);
        Assert.Contains("currency", error.Message);
    }

    [Fact]
    public async Task Optional_columns_may_be_left_out_of_the_header()
    {
        var result = await ParseText("broker,symbol,market,quantity,avg_buy_price,currency\nMeitav,teva,Tase,1,2.5,Ils\n");

        Assert.Empty(result.Errors);
        Assert.Equal("TEVA", Assert.Single(result.Positions).Symbol);
    }

    [Fact]
    public async Task Enums_are_case_insensitive_and_values_are_trimmed()
    {
        var result = await ParseText(PositionHeader + " meitav , tevA , tase , 10 , 5 , ils , , \n");

        Assert.Empty(result.Errors);
        var p = Assert.Single(result.Positions);
        Assert.Equal(Broker.Meitav, p.Broker);
        Assert.Equal("TEVA", p.Symbol);
    }

    [Fact]
    public async Task Numeric_enum_values_are_rejected()
    {
        var result = await ParseText(PositionHeader + "1,TEVA,Tase,10,5,Ils,,\n");
        Assert.Contains("ברוקר", Assert.Single(result.Errors).Message);
    }

    [Theory]
    [InlineData("1,000", 6)]
    [InlineData("1e3", 6)]
    [InlineData("abc", 6)]
    [InlineData("1.1234567", 6)]
    public async Task Bad_quantities_are_rejected(string quantity, int _)
    {
        var result = await ParseText(PositionHeader + $"Meitav,TEVA,Tase,\"{quantity}\",5,Ils,,\n");
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public async Task Price_with_too_many_decimals_is_rejected_not_rounded()
    {
        var result = await ParseText(PositionHeader + "Meitav,TEVA,Tase,1,5.12345,Ils,,\n");
        Assert.Contains("ספרות אחרי הנקודה", Assert.Single(result.Errors).Message);
    }

    [Fact]
    public async Task Zero_price_is_allowed_but_zero_quantity_is_not()
    {
        Assert.Empty((await ParseText(PositionHeader + "Meitav,TEVA,Tase,1,0,Ils,,\n")).Errors);
        Assert.NotEmpty((await ParseText(PositionHeader + "Meitav,TEVA,Tase,0,1,Ils,,\n")).Errors);
    }

    [Fact]
    public async Task Tase_must_pair_with_ils_and_us_with_usd()
    {
        Assert.Contains("אינם תואמים", Assert.Single((await ParseText(PositionHeader + "Meitav,TEVA,Tase,1,1,Usd,,\n")).Errors).Message);
        Assert.Contains("אינם תואמים", Assert.Single((await ParseText(PositionHeader + "Colmex,AAPL,Us,1,1,Ils,,\n")).Errors).Message);
    }

    [Fact]
    public async Task Same_symbol_at_two_brokers_is_not_a_duplicate()
    {
        var result = await ParseText(PositionHeader + "Meitav,AAPL,Us,1,1,Usd,,\nColmex,AAPL,Us,2,1,Usd,,\n");

        Assert.Empty(result.Errors);
        Assert.Equal(2, result.Positions.Count);
    }

    [Fact]
    public async Task Quoted_field_with_a_comma_is_one_field()
    {
        var result = await ParseText(PositionHeader + "Meitav,TEVA,Tase,1,1,Ils,\"Health, Pharma\",Israel\n");

        Assert.Empty(result.Errors);
        Assert.Equal("Health, Pharma", Assert.Single(result.Positions).Sector);
    }

    [Fact]
    public async Task Windows_line_endings_and_blank_lines_are_fine_and_line_numbers_stay_physical()
    {
        var result = await ParseText(PositionHeader.Replace("\n", "\r\n") + "\r\nMeitav,TEVA,Tase,x,1,Ils,,\r\n");

        var error = Assert.Single(result.Errors);
        Assert.Equal(3, error.Line);
    }

    [Fact]
    public async Task Row_with_the_wrong_number_of_columns_is_reported()
    {
        var result = await ParseText(PositionHeader + "Meitav,TEVA,Tase,1,1\n");
        Assert.Contains("מספר העמודות", Assert.Single(result.Errors).Message);
    }

    [Fact]
    public async Task Bad_quoting_is_reported_with_the_line()
    {
        var result = await ParseText(PositionHeader + "Meitav,TE\"VA,Tase,1,1,Ils,,\n");
        Assert.Equal(2, result.Errors[0].Line);
    }

    [Fact]
    public async Task File_that_is_not_utf8_is_rejected_with_a_clear_message()
    {
        var bytes = Encoding.Latin1.GetBytes(PositionHeader + "Meitav,TEVA,Tase,1,1,Ils,\u00e0\u00e1,\n");
        var result = await _parser.ParseAsync(new MemoryStream(bytes), CancellationToken.None);

        Assert.Contains("UTF-8", Assert.Single(result.Errors).Message);
    }

    [Fact]
    public async Task Trades_need_an_offset_in_the_date()
    {
        var withoutOffset = await ParseText(TradeHeader + "Meitav,TEVA,Tase,Buy,1,1,Ils,2026-03-02T09:45:00,A1\n");
        var withZ = await ParseText(TradeHeader + "Meitav,TEVA,Tase,Buy,1,1,Ils,2026-03-02T09:45:00Z,A1\n");

        Assert.Contains("תאריך", Assert.Single(withoutOffset.Errors).Message);
        Assert.Empty(withZ.Errors);
    }

    [Fact]
    public async Task Trades_need_an_external_id_and_it_must_be_unique_per_broker()
    {
        var missing = await ParseText(TradeHeader + "Meitav,TEVA,Tase,Buy,1,1,Ils,2026-03-02T09:45:00Z,\n");
        var duplicate = await ParseText(TradeHeader
            + "Meitav,TEVA,Tase,Buy,1,1,Ils,2026-03-02T09:45:00Z,A1\n"
            + "Meitav,NICE,Tase,Buy,1,1,Ils,2026-03-02T09:45:00Z,A1\n");
        var otherBroker = await ParseText(TradeHeader
            + "Meitav,TEVA,Tase,Buy,1,1,Ils,2026-03-02T09:45:00Z,A1\n"
            + "Colmex,AAPL,Us,Buy,1,1,Usd,2026-03-02T09:45:00Z,A1\n");

        Assert.Contains("external_id", Assert.Single(missing.Errors).Message);
        Assert.Contains("שורה כפולה", Assert.Single(duplicate.Errors).Message);
        Assert.Empty(otherBroker.Errors);
    }

    [Fact]
    public async Task Trade_side_must_be_buy_or_sell()
    {
        var result = await ParseText(TradeHeader + "Meitav,TEVA,Tase,Hold,1,1,Ils,2026-03-02T09:45:00Z,A1\n");
        Assert.Contains("side", Assert.Single(result.Errors).Message);
    }

    [Fact]
    public async Task More_than_the_row_limit_is_rejected()
    {
        var sb = new StringBuilder(PositionHeader);
        for (var i = 0; i < GenericCsvImportParser.MaxRows + 1; i++) sb.Append($"Meitav,S{i},Tase,1,1,Ils,,\n");

        var result = await ParseText(sb.ToString());

        Assert.Contains("ארוך מדי", result.Errors.Last().Message);
    }

    [Theory]
    [InlineData("positions.csv", "broker,symbol,market,quantity", true)]
    [InlineData("POSITIONS.CSV", "BROKER,SYMBOL,MARKET,quantity", true)]
    [InlineData("positions.xlsx", "broker,symbol,market,quantity", false)]
    [InlineData("positions.csv", "name,value", false)]
    public void CanParse_checks_extension_and_header(string fileName, string head, bool expected)
    {
        Assert.Equal(expected, _parser.CanParse(fileName, Encoding.UTF8.GetBytes(head)));
    }

    [Fact]
    public void CanParse_accepts_a_utf8_bom()
    {
        var head = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("broker,symbol,market,quantity")).ToArray();
        Assert.True(_parser.CanParse("x.csv", head));
    }
}
