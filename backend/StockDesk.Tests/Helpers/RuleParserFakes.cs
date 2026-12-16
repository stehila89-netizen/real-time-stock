using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services.RuleParsing;

namespace StockDesk.Tests.Helpers;

/// <summary>Replaces the network: returns a recorded answer (or throws) and remembers every request it got.</summary>
public sealed class FakeClaudeClient : IClaudeMessageClient
{
    public string? Answer { get; set; }
    public Exception? Failure { get; set; }
    public List<ClaudeRequest> Requests { get; } = [];

    public Task<string?> CompleteJsonAsync(ClaudeRequest request, CancellationToken ct)
    {
        Requests.Add(request);
        if (Failure is not null)
            throw Failure;
        return Task.FromResult(Answer);
    }

    public static string Rule(string type, string symbol = "", string groupKind = "none", string groupValue = "", decimal threshold = 10) =>
        System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["outcome"] = "rule", ["type"] = type, ["symbol"] = symbol,
            ["group_kind"] = groupKind, ["group_value"] = groupValue, ["threshold"] = threshold,
        });

    public const string CannotMap =
        """{"outcome":"cannot_map","type":"none","symbol":"","group_kind":"none","group_value":"","threshold":0}""";
}

/// <summary>A parser service wired to an in-memory portfolio and a fake Claude client.</summary>
public sealed class RuleParserHarness : IDisposable
{
    private readonly StockDeskDbContext _db;
    public FakeClaudeClient Client { get; } = new();
    public ListLogger<ClaudeRuleParserService> Log { get; } = new();
    public ClaudeRuleParserService Service { get; }

    public RuleParserHarness(string model = "test-model")
    {
        _db = new StockDeskDbContext(new DbContextOptionsBuilder<StockDeskDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        _db.Positions.AddRange(
            Position("TEVA", Market.Tase, "Healthcare", "Israel", Currency.Ils),
            Position("AAPL", Market.Us, "Technology", "United States", Currency.Usd),
            Position("MSFT", Market.Us, "Technology", "United States", Currency.Usd));
        _db.SaveChanges();
        Service = new ClaudeRuleParserService(Client, new PositionRepository(_db),
            Microsoft.Extensions.Options.Options.Create(new AnthropicOptions { Model = model }), Log);
    }

    private static Position Position(string symbol, Market market, string sector, string country, Currency currency) => new()
    {
        Broker = Broker.Meitav, Symbol = symbol, Market = market, Quantity = 1234, AvgBuyPrice = 987.65m,
        Currency = currency, Sector = sector, Country = country, UpdatedAt = DateTimeOffset.UnixEpoch,
    };

    public void Dispose() => _db.Dispose();
}
