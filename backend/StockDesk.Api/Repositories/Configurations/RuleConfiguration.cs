using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockDesk.Api.Models;

namespace StockDesk.Api.Repositories.Configurations;

public class RuleConfiguration : IEntityTypeConfiguration<Rule>
{
    public void Configure(EntityTypeBuilder<Rule> builder)
    {
        builder.ToTable("Rule");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.GroupKind).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Symbol).HasMaxLength(20);
        builder.Property(r => r.GroupValue).HasMaxLength(100);
        builder.Property(r => r.Threshold).HasPrecision(9, 4);
    }
}
