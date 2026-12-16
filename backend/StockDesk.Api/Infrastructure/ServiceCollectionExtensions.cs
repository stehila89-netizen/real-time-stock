using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StockDesk.Api.Options;
using StockDesk.Api.Parsers;
using StockDesk.Api.Providers;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services;
using StockDesk.Api.Services.RuleParsing;
using StockDesk.Api.Services.Rules;

namespace StockDesk.Api.Infrastructure;

public static class ServiceCollectionExtensions
{
    public const string FrontendCorsPolicy = "frontend";
    public const string FrontendOrigin = "http://localhost:4200";

    public static IServiceCollection AddStockDesk(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<MarketDataOptions>(config.GetSection(MarketDataOptions.Section));
        services.Configure<FinnhubOptions>(config.GetSection(FinnhubOptions.Section));
        services.Configure<FxOptions>(config.GetSection(FxOptions.Section));
        services.Configure<MarketCalendarOptions>(config.GetSection(MarketCalendarOptions.Section));
        services.Configure<AnthropicOptions>(config.GetSection(AnthropicOptions.Section));

        services.AddDbContext<StockDeskDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("StockDesk")));

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<ITradeRepository, TradeRepository>();
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<IRuleRepository, RuleRepository>();
        services.AddScoped<IRuleService, RuleService>();
        services.AddScoped<IRuleEvaluationService, RuleEvaluationService>();
        services.AddSingleton<IRuleEvaluator, MaxPositionEvaluator>();
        services.AddSingleton<IRuleEvaluator, MaxGroupEvaluator>();
        services.AddSingleton<IRuleEvaluator, DrawdownEvaluator>();
        services.AddSingleton<IRuleEvaluator, DailyChangeEvaluator>();
        services.AddSingleton<IViolationNotifier, ViolationNotifier>();
        services.AddSingleton<IClaudeMessageClient, AnthropicMessageClient>();
        services.AddScoped<IRuleParserService, ClaudeRuleParserService>();
        services.AddScoped<IPortfolioService, PortfolioService>();
        services.AddScoped<IQuoteService, QuoteService>();
        services.AddScoped<IPositionService, PositionService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddSingleton<IBrokerImportParser, GenericCsvImportParser>();

        // Market data: one provider per market, chosen by the poller. Only prices, never orders.
        services.AddSingleton<IMarketCalendarService, MarketCalendarService>();
        services.AddSingleton<FinnhubRateLimiter>();
        services.AddTransient<IMarketDataProvider, TaseStubMarketDataProvider>();
        services.AddHttpClient<FinnhubMarketDataProvider>((sp, client) =>
            {
                client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<FinnhubOptions>>().Value.BaseUrl);
            })
            .AddStandardResilienceHandler(resilience =>
            {
                // Retry server errors and network failures once; never retry a 429 (that would burn the budget).
                resilience.Retry.MaxRetryAttempts = 1;
                resilience.Retry.ShouldHandle = args => ValueTask.FromResult(
                    args.Outcome.Exception is HttpRequestException
                    || args.Outcome.Result is { StatusCode: >= System.Net.HttpStatusCode.InternalServerError });
            });
        services.AddTransient<IMarketDataProvider>(sp => sp.GetRequiredService<FinnhubMarketDataProvider>());
        services.AddHostedService<PricePollingService>();

        services.AddCors(cors => cors.AddPolicy(FrontendCorsPolicy, policy => policy
            .WithOrigins(FrontendOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

        return services;
    }
}
