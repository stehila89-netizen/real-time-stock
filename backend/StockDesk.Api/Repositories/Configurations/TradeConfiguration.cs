using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories.Configurations;

public class TradeConfiguration : IEntityTypeConfiguration<Trade>
{
    public void Configure(EntityTypeBuilder<Trade> builder)
    {
        builder.ToTable("Trade");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Broker).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Market).HasConversion<string>().HasMaxLength(10);
        builder.Property(t => t.Side).HasConversion<string>().HasMaxLength(10);
        builder.Property(t => t.Currency).HasConversion<string>().HasMaxLength(10);
        builder.Property(t => t.Symbol).HasMaxLength(20).IsRequired();
        builder.Property(t => t.Quantity).HasPrecision(18, 6);
        builder.Property(t => t.Price).HasPrecision(18, 4);
        builder.Property(t => t.ExternalId).HasMaxLength(64).IsRequired();
        builder.HasIndex(t => new { t.Broker, t.ExternalId }).IsUnique();
    }
}
