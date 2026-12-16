using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Api;

/// <summary>Each test gets its own factory, so each has its own empty in-memory database.</summary>
public class ImportApiTests
{
    private static MultipartFormDataContent Upload(byte[] bytes, string fileName = "file.csv", string? format = null)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        content.Add(file, "file", fileName);
        if (format is not null) content.Add(new StringContent(format), "format");
        return content;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Valid_positions_file_is_imported_and_listed()
    {
        using var factory = new StockDeskFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/import", Upload(SampleFiles.Bytes("generic-positions.csv"), "generic-positions.csv"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        Assert.Equal("GenericCsv", body.GetProperty("format").GetString());
        Assert.Equal("Positions", body.GetProperty("kind").GetString());
        Assert.Equal(6, body.GetProperty("positionsImported").GetInt32());
        Assert.Equal(0, body.GetProperty("errors").GetArrayLength());

        var list = await Json(await client.GetAsync("/api/position"));
        Assert.Equal(6, list.GetArrayLength());
        var teva = list.EnumerateArray().Single(p => p.GetProperty("symbol").GetString() == "TEVA");
        Assert.Equal("Meitav", teva.GetProperty("broker").GetString());
        Assert.Equal("Tase", teva.GetProperty("market").GetString());
        Assert.Equal(120m, teva.GetProperty("quantity").GetDecimal());
        Assert.Equal(48.35m, teva.GetProperty("avgBuyPrice").GetDecimal());
        Assert.Equal("Ils", teva.GetProperty("currency").GetString());

        var portfolio = await Json(await client.GetAsync("/api/portfolio"));
        Assert.Equal(6, portfolio.GetProperty("positionCount").GetInt32());
    }

    [Fact]
    public async Task Importing_twice_keeps_six_positions()
    {
        using var factory = new StockDeskFactory();
        var client = factory.CreateClient();

        await client.PostAsync("/api/import", Upload(SampleFiles.Bytes("generic-positions.csv")));
        await client.PostAsync("/api/import", Upload(SampleFiles.Bytes("generic-positions.csv")));

        Assert.Equal(6, (await Json(await client.GetAsync("/api/position"))).GetArrayLength());
    }

    [Fact]
    public async Task Trades_file_reports_imported_and_skipped_counts()
    {
        using var factory = new StockDeskFactory();
        var client = factory.CreateClient();

        var first = await Json(await client.PostAsync("/api/import", Upload(SampleFiles.Bytes("generic-trades.csv"))));
        var second = await Json(await client.PostAsync("/api/import", Upload(SampleFiles.Bytes("generic-trades.csv"))));

        Assert.Equal("Trades", first.GetProperty("kind").GetString());
        Assert.Equal(6, first.GetProperty("tradesImported").GetInt32());
        Assert.Equal(0, second.GetProperty("tradesImported").GetInt32());
        Assert.Equal(6, second.GetProperty("tradesSkipped").GetInt32());
    }

    [Fact]
    public async Task Invalid_file_returns_422_with_line_errors_and_changes_nothing()
    {
        using var factory = new StockDeskFactory();
        var client = factory.CreateClient();
        await client.PostAsync("/api/import", Upload(SampleFiles.Bytes("generic-positions.csv")));

        var response = await client.PostAsync("/api/import", Upload(SampleFiles.Bytes("generic-positions-invalid.csv")));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        var body = JsonDocument.Parse(raw).RootElement;
        Assert.Equal("validation_failed", body.GetProperty("error").GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("requestId").GetString()));
        var errors = body.GetProperty("error").GetProperty("details").GetProperty("errors");
        Assert.Equal(8, errors.GetArrayLength());
        Assert.Equal(3, errors[0].GetProperty("line").GetInt32());
        Assert.DoesNotContain("StackTrace", raw);
        Assert.DoesNotContain("48.35", raw);

        Assert.Equal(6, (await Json(await client.GetAsync("/api/position"))).GetArrayLength());
    }

    [Fact]
    public async Task File_over_the_limit_returns_413_in_the_standard_shape()
    {
        using var factory = new StockDeskFactory();
        var client = factory.CreateClient();
        var big = new byte[5 * 1024 * 1024 + 10];
        Array.Fill(big, (byte)'a');

        var response = await client.PostAsync("/api/import", Upload(big));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        var body = await Json(response);
        Assert.Equal("payload_too_large", body.GetProperty("error").GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("requestId").GetString()));
    }

    [Fact]
    public async Task Missing_file_returns_400()
    {
        using var factory = new StockDeskFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/import", new MultipartFormDataContent());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.True(JsonDocument.Parse(raw).RootElement.TryGetProperty("error", out var error), raw);
        Assert.Equal("bad_request", error.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Unknown_format_value_returns_400()
    {
        using var factory = new StockDeskFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/import", Upload(SampleFiles.Bytes("generic-positions.csv"), format: "Nope"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Non_csv_upload_returns_422_not_500()
    {
        using var factory = new StockDeskFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsync("/api/import", Upload([0x50, 0x4B, 0x03, 0x04], "positions.xlsx"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Health_reports_the_environment_name()
    {
        using var factory = new StockDeskFactory();
        var body = await Json(await factory.CreateClient().GetAsync("/api/health"));

        Assert.Equal("ok", body.GetProperty("status").GetString());
        Assert.Equal("Development", body.GetProperty("environment").GetString());
    }
}
