using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories.Configurations;

public class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> builder)
    {
        builder.ToTable("Quote");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Symbol).HasMaxLength(20).IsRequired();
        builder.Property(q => q.Market).HasConversion<string>().HasMaxLength(10);
        builder.Property(q => q.Currency).HasConversion<string>().HasMaxLength(10);
        builder.Property(q => q.Price).HasPrecision(18, 4);
        builder.Property(q => q.PreviousClose).HasPrecision(18, 4);
        builder.HasIndex(q => new { q.Symbol, q.Market }).IsUnique();
    }
}
