using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StockDesk.Api.Repositories;

namespace StockDesk.Tests.Api;

/// <summary>Runs the real API with an in-memory database instead of LocalDB.</summary>
public class StockDeskFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<StockDeskDbContext>>();
            // EF Core registers per-context option configuration under an internal interface; match it by name.
            foreach (var d in services.Where(d => d.ServiceType.IsGenericType
                         && d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration")
                         && d.ServiceType.GenericTypeArguments[0] == typeof(StockDeskDbContext)).ToList())
                services.Remove(d);
            services.AddDbContext<StockDeskDbContext>(o => o.UseInMemoryDatabase(_dbName));
        });
    }
}
