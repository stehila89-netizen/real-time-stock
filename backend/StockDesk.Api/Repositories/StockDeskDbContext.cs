using Microsoft.EntityFrameworkCore;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories;

public class StockDeskDbContext(DbContextOptions<StockDeskDbContext> options) : DbContext(options)
{
    public DbSet<Position> Positions => Set<Position>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StockDeskDbContext).Assembly);
    }
}
