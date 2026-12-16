using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using StockDesk.Api.Dtos;
using StockDesk.Api.Models;
using StockDesk.Api.Options;
using StockDesk.Api.Providers;
using StockDesk.Api.Repositories;
using StockDesk.Tests.Helpers;

namespace StockDesk.Tests.Api;

public class MarketDataApiTests
{
    [Fact]
    public async Task Screen_requests_never_call_a_provider()
    {
        var spy = new FakeMarketDataProvider(Market.Us);
        await using var factory = new StockDeskFactory().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            // Take the background poller out so only HTTP requests could cause a provider call.
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IMarketDataProvider>();
            services.AddSingleton<IMarketDataProvider>(spy);
        }));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StockDeskDbContext>();
            db.Positions.Add(new Position { Broker = Broker.Colmex, Symbol = "AAPL", Market = Market.Us, Currency = Currency.Usd, Quantity = 1 });
            await db.SaveChangesAsync();
        }
        var client = factory.CreateClient();

        Assert.True((await client.GetAsync("/api/portfolio")).IsSuccessStatusCode);
        Assert.True((await client.GetAsync("/api/position")).IsSuccessStatusCode);
        Assert.True((await client.GetAsync("/api/quote")).IsSuccessStatusCode);

        Assert.Empty(spy.Calls);
    }

    [Fact]
    public async Task Quote_endpoint_lists_stored_quotes_with_their_flags()
    {
        await using var factory = new StockDeskFactory().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.RemoveAll<IHostedService>()));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StockDeskDbContext>();
            db.Quotes.Add(new Quote
            {
                Symbol = "TEVA", Market = Market.Tase, Currency = Currency.Ils, Price = 50m, PreviousClose = 48m,
                AsOf = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero), IsStub = true,
            });
            await db.SaveChangesAsync();
        }

        var quotes = await factory.CreateClient().GetFromJsonAsync<List<QuoteDto>>("/api/quote");

        var quote = Assert.Single(quotes!);
        Assert.Equal(("TEVA", "Tase", 50m, true, false), (quote.Symbol, quote.Market, quote.Price, quote.IsStub, quote.IsStale));
        Assert.Equal(4.1667m, quote.DayChangePercent);
    }

    [Fact]
    public void The_shipped_configuration_binds_the_market_calendars_and_keeps_the_key_empty()
    {
        // Read the shipped file only (no user-secrets, no environment), exactly as committed.
        using var factory = new StockDeskFactory();
        var root = factory.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
        var shipped = new ConfigurationBuilder().SetBasePath(root).AddJsonFile("appsettings.json").Build();
        var calendar = shipped.GetSection(MarketCalendarOptions.Section).Get<MarketCalendarOptions>()!;
        var finnhub = shipped.GetSection(FinnhubOptions.Section).Get<FinnhubOptions>()!;

        var us = calendar.Markets[Market.Us];
        Assert.Equal(new TimeOnly(9, 30), us.Open);
        Assert.Equal(new TimeOnly(16, 0), us.Close);
        Assert.Contains(new DateOnly(2026, 12, 25), us.Holidays);
        var early = Assert.Single(us.EarlyCloses, e => e.Date == new DateOnly(2026, 11, 27));
        Assert.Equal(new TimeOnly(13, 0), early.Close);
        Assert.Equal(3, us.EarlyCloses.Count);
        Assert.Equal("Israel Standard Time", calendar.Markets[Market.Tase].TimeZoneId);
        Assert.Contains(DayOfWeek.Friday, calendar.Markets[Market.Tase].TradingDays);
        var friday = Assert.Single(calendar.Markets[Market.Tase].DayCloses);
        Assert.Equal((DayOfWeek.Friday, new TimeOnly(14, 0)), (friday.Day, friday.Close));
        // Not Assert.Equal: a failure message would print the value of a real key.
        Assert.True(string.IsNullOrEmpty(finnhub.ApiKey), "appsettings.json must keep Finnhub:ApiKey empty");
    }
}
