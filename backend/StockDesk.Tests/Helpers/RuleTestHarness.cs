using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services;
using StockDesk.Api.Services.Rules;

namespace StockDesk.Tests.Helpers;

/// <summary>Real rule repositories, evaluators and services on an in-memory database, with a recording hub.</summary>
public sealed class RuleTestHarness : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private readonly ServiceProvider _services;

    public FakeHubContext Hub { get; } = new();
    public FakeViolationNotifier FakeNotifier { get; } = new();
    public ListLogger<ViolationNotifier> NotifierLog { get; } = new();

    public RuleTestHarness(decimal usdIls = 0m)
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<StockDeskDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<IRuleRepository, RuleRepository>();
        services.AddScoped<IRuleEvaluationService, RuleEvaluationService>();
        services.AddSingleton<IRuleEvaluator, MaxPositionEvaluator>();
        services.AddSingleton<IRuleEvaluator, MaxGroupEvaluator>();
        services.AddSingleton<IRuleEvaluator, DrawdownEvaluator>();
        services.AddSingleton<IRuleEvaluator, DailyChangeEvaluator>();
        services.AddSingleton<TimeProvider>(new MutableClock(Now));
        services.Configure<FxOptions>(o => o.UsdIls = usdIls);
        _services = services.BuildServiceProvider();

        Notifier = new ViolationNotifier(_services.GetRequiredService<IServiceScopeFactory>(), Hub, NotifierLog);
    }

    public ViolationNotifier Notifier { get; }

    public T Run<T>(Func<IServiceProvider, T> action)
    {
        using var scope = _services.CreateScope();
        return action(scope.ServiceProvider);
    }

    public void Seed(IEnumerable<Position>? positions = null, IEnumerable<Quote>? quotes = null, IEnumerable<Rule>? rules = null)
    {
        Run(sp =>
        {
            var db = sp.GetRequiredService<StockDeskDbContext>();
            if (positions is not null) db.Positions.AddRange(positions);
            if (quotes is not null) db.Quotes.AddRange(quotes);
            if (rules is not null) db.Rules.AddRange(rules);
            db.SaveChanges();
            return 0;
        });
    }

    public void SetPrice(string symbol, decimal price) => Run(sp =>
    {
        var db = sp.GetRequiredService<StockDeskDbContext>();
        db.Quotes.Single(q => q.Symbol == symbol).Price = price;
        db.SaveChanges();
        return 0;
    });

    public RuleService CreateRuleService(Action<IServiceProvider>? _ = null)
    {
        var scope = _services.CreateScope();
        return new RuleService(scope.ServiceProvider.GetRequiredService<IRuleRepository>(), FakeNotifier, new MutableClock(Now));
    }

    public Task<StockDesk.Api.Dtos.ViolationsDto> Evaluate() =>
        _services.CreateScope().ServiceProvider.GetRequiredService<IRuleEvaluationService>().EvaluateAsync(CancellationToken.None);

    public void Dispose() => _services.Dispose();
}
