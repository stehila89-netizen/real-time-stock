using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using StockDesk.Api.Dtos;
using StockDesk.Api.Services.RuleParsing;

namespace StockDesk.Tests.Api;

public class RuleParseApiTests
{
    private sealed class FakeParser(RuleParseResult result) : IRuleParserService
    {
        public int Calls { get; private set; }
        public Task<RuleParseResult> ParseAsync(string text, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private static WebApplicationFactory<Program> With(FakeParser parser) =>
        new StockDeskFactory().WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            s.RemoveAll<IHostedService>();
            s.RemoveAll<IRuleParserService>();
            s.AddSingleton<IRuleParserService>(parser);
        }));

    private static readonly RuleParseResult Ok =
        new(new RuleRequestDto("DailyChange", "TEVA", null, null, 5));

    [Fact]
    public async Task A_successful_parse_returns_the_rule_and_saves_nothing()
    {
        await using var factory = With(new FakeParser(Ok));
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/rule/parse", new { text = "טבע יורדת 5% ביום" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var preview = (await response.Content.ReadFromJsonAsync<RulePreviewDto>())!;
        Assert.Equal(("DailyChange", "TEVA", 5m), (preview.Rule.Type, preview.Rule.Symbol, preview.Rule.Threshold));
        Assert.Empty((await client.GetFromJsonAsync<List<RuleDto>>("/api/rule"))!);
    }

    [Theory]
    [InlineData(RuleParseCodes.Unclear, 422)]
    [InlineData(RuleParseCodes.UnknownSymbol, 422)]
    [InlineData(RuleParseCodes.ValueInvalid, 422)]
    [InlineData(RuleParseCodes.ParserUnavailable, 503)]
    public async Task A_failed_parse_uses_the_standard_error_shape(string code, int status)
    {
        await using var factory = With(new FakeParser(RuleParseResult.Fail(code, "הודעה בעברית")));
        var response = await factory.CreateClient().PostAsJsonAsync("/api/rule/parse", new { text = "משפט" });

        Assert.Equal(status, (int)response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, body.RootElement.GetProperty("error").GetProperty("code").GetString());
        Assert.Equal("הודעה בעברית", body.RootElement.GetProperty("error").GetProperty("message").GetString());
        Assert.True(body.RootElement.TryGetProperty("requestId", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    public async Task An_empty_sentence_is_rejected_before_any_call(string? text)
    {
        var parser = new FakeParser(Ok);
        await using var factory = With(parser);
        var response = await factory.CreateClient().PostAsJsonAsync("/api/rule/parse", new { text });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(0, parser.Calls);
    }

    [Fact]
    public async Task A_sentence_over_500_characters_is_rejected_before_any_call()
    {
        var parser = new FakeParser(Ok);
        await using var factory = With(parser);
        var client = factory.CreateClient();

        var tooLong = await client.PostAsJsonAsync("/api/rule/parse", new { text = new string('א', 501) });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooLong.StatusCode);
        Assert.Equal(0, parser.Calls);

        var atLimit = await client.PostAsJsonAsync("/api/rule/parse", new { text = new string('א', 500) });
        Assert.Equal(HttpStatusCode.OK, atLimit.StatusCode);
    }

    [Fact]
    public async Task A_body_that_is_not_text_is_rejected_before_any_call()
    {
        var parser = new FakeParser(Ok);
        await using var factory = With(parser);
        var response = await factory.CreateClient().PostAsJsonAsync("/api/rule/parse", new { text = 123 });

        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(0, parser.Calls);
    }

    [Fact]
    public async Task Without_a_key_the_real_parser_answers_parser_unavailable_and_never_calls_out()
    {
        // The test factory blanks the Anthropic key (user-secrets included), so the real client cannot reach the network.
        await using var factory = new StockDeskFactory().WithWebHostBuilder(b => b.ConfigureServices(s => s.RemoveAll<IHostedService>()));
        var response = await factory.CreateClient().PostAsJsonAsync("/api/rule/parse", new { text = "טבע יורדת 5% ביום" });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains(RuleParseCodes.ParserUnavailable, await response.Content.ReadAsStringAsync());
    }
}
