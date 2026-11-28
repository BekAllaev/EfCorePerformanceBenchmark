using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EfCorePerformanceBenchmark.Context.Configurations;

public class GuidProductConfiguration : IEntityTypeConfiguration<GuidProduct>
{
    public void Configure(EntityTypeBuilder<GuidProduct> builder)
    {
        builder.ToTable("GuidProducts");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).HasMaxLength(ColumnLengths.Name).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(ColumnLengths.Description);
        builder.Property(p => p.DeliveredAt).HasColumnType("datetime2");

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
