using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories.Configurations;

public class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.ToTable("Position");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Broker).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Market).HasConversion<string>().HasMaxLength(10);
        builder.Property(p => p.Currency).HasConversion<string>().HasMaxLength(10);
        builder.Property(p => p.Symbol).HasMaxLength(20).IsRequired();
        builder.Property(p => p.Quantity).HasPrecision(18, 6);
        builder.Property(p => p.AvgBuyPrice).HasPrecision(18, 4);
        builder.Property(p => p.Sector).HasMaxLength(100);
        builder.Property(p => p.Country).HasMaxLength(100);
        builder.HasIndex(p => new { p.Broker, p.Symbol, p.Market }).IsUnique();
    }
}
