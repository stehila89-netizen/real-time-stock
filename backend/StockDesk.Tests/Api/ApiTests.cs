using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace StockDesk.Tests.Api;

public class ApiTests(StockDeskFactory factory) : IClassFixture<StockDeskFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_returns_ok()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Portfolio_returns_the_empty_summary_shape()
    {
        var response = await _client.GetAsync("/api/portfolio");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, body.GetProperty("positionCount").GetInt32());
        Assert.Equal(JsonValueKind.String, body.GetProperty("asOf").ValueKind);
        Assert.Equal(0, body.GetProperty("totals").GetArrayLength());
        var exposure = body.GetProperty("exposure");
        foreach (var key in new[] { "stock", "sector", "country", "currency" })
            Assert.Equal(0, exposure.GetProperty(key).GetArrayLength());
    }

    [Fact]
    public async Task Unknown_route_returns_the_standard_error_shape()
    {
        var response = await _client.GetAsync("/api/nothing-here");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("not_found", body.GetProperty("error").GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("error").GetProperty("message").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("requestId").GetString()));
    }

    [Fact]
    public async Task Cors_allows_only_the_frontend_origin()
    {
        var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        allowed.Headers.Add("Origin", "http://localhost:4200");
        var other = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        other.Headers.Add("Origin", "http://evil.example");

        var allowedResponse = await _client.SendAsync(allowed);
        var otherResponse = await _client.SendAsync(other);

        Assert.True(allowedResponse.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(otherResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
