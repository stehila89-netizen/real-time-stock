using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Options;
using StockDesk.Api.Parsers;
using StockDesk.Api.Repositories;
using StockDesk.Api.Services;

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

        services.AddDbContext<StockDeskDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("StockDesk")));

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<ITradeRepository, TradeRepository>();
        services.AddScoped<IPortfolioService, PortfolioService>();
        services.AddScoped<IPositionService, PositionService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddSingleton<IBrokerImportParser, GenericCsvImportParser>();

        services.AddCors(cors => cors.AddPolicy(FrontendCorsPolicy, policy => policy
            .WithOrigins(FrontendOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

        return services;
    }
}
