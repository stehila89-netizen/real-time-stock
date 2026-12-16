using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using StockDesk.Api.Dtos;
using StockDesk.Api.Models;
using StockDesk.Api.Repositories;

namespace StockDesk.Tests.Api;

public class RuleApiTests
{
    private static StockDeskFactory Quiet() => new();

    private static HttpClient Client(StockDeskFactory factory, out WebApplicationFactoryHolder holder)
    {
        holder = new WebApplicationFactoryHolder(factory.WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.RemoveAll<IHostedService>())));
        return holder.Factory.CreateClient();
    }

    private sealed class WebApplicationFactoryHolder(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory) : IAsyncDisposable
    {
        public Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> Factory { get; } = factory;
        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }

    private static object Body(string type = "MaxPosition", string? symbol = null, decimal threshold = 10, bool enabled = true,
        string? groupKind = null, string? groupValue = null) =>
        new { type, symbol, groupKind, groupValue, threshold, enabled };

    [Fact]
    public async Task Rules_can_be_created_listed_updated_and_deleted()
    {
        var client = Client(Quiet(), out var holder);
        await using var _ = holder;

        var created = await client.PostAsJsonAsync("/api/rule", Body(symbol: "teva", threshold: 12.5m));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var rule = (await created.Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.Equal(("MaxPosition", "TEVA", 12.5m, true), (rule.Type, rule.Symbol, rule.Threshold, rule.Enabled));

        var list = await client.GetFromJsonAsync<List<RuleDto>>("/api/rule");
        Assert.Equal(rule.Id, Assert.Single(list!).Id);

        var updated = await client.PutAsJsonAsync($"/api/rule/{rule.Id}", Body("Drawdown", threshold: 20, enabled: false));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var changed = (await updated.Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.Equal(("Drawdown", null, 20m, false), (changed.Type, changed.Symbol, changed.Threshold, changed.Enabled));

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/rule/{rule.Id}")).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<RuleDto>>("/api/rule"))!);
    }

    [Fact]
    public async Task An_invalid_rule_gets_422_in_the_standard_error_shape()
    {
        var client = Client(Quiet(), out var holder);
        await using var _ = holder;

        var response = await client.PostAsJsonAsync("/api/rule", Body(threshold: 0));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation_failed", json.GetProperty("error").GetProperty("code").GetString());
        Assert.NotEmpty(json.GetProperty("error").GetProperty("message").GetString()!);
        Assert.Equal(1, json.GetProperty("error").GetProperty("details").GetProperty("errors").GetArrayLength());
        Assert.False(string.IsNullOrEmpty(json.GetProperty("requestId").GetString()));
    }

    [Fact]
    public async Task A_missing_rule_gets_404_in_the_standard_error_shape()
    {
        var client = Client(Quiet(), out var holder);
        await using var _ = holder;

        var put = await client.PutAsJsonAsync("/api/rule/999", Body());
        var delete = await client.DeleteAsync("/api/rule/999");

        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        var json = await delete.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("not_found", json.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_malformed_body_gets_the_standard_400()
    {
        var client = Client(Quiet(), out var holder);
        await using var _ = holder;

        var response = await client.PostAsync("/api/rule", new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("bad_request", json.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task The_violation_endpoint_reports_a_broken_rule_as_a_fact()
    {
        var factory = Quiet().WithWebHostBuilder(b => b.ConfigureServices(s => s.RemoveAll<IHostedService>()));
        await using var _ = factory;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StockDeskDbContext>();
            db.Positions.AddRange(
                new Position { Symbol = "TEVA", Market = Market.Tase, Quantity = 3, Currency = Currency.Ils, Broker = Broker.Meitav },
                new Position { Symbol = "NICE", Market = Market.Tase, Quantity = 7, Currency = Currency.Ils, Broker = Broker.Meitav });
            db.Quotes.AddRange(
                new Quote { Symbol = "TEVA", Market = Market.Tase, Price = 100m, PreviousClose = 100m, Currency = Currency.Ils, AsOf = DateTimeOffset.UtcNow },
                new Quote { Symbol = "NICE", Market = Market.Tase, Price = 100m, PreviousClose = 100m, Currency = Currency.Ils, AsOf = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        var client = factory.CreateClient();

        await client.PostAsJsonAsync("/api/rule", Body(threshold: 50));
        var result = (await client.GetFromJsonAsync<ViolationsDto>("/api/violation"))!;

        var violation = Assert.Single(result.Violations);
        Assert.Equal(("NICE", 70m, 50m), (violation.Subject, violation.Actual, violation.Limit));
        Assert.Empty(result.NotChecked);
    }
}
