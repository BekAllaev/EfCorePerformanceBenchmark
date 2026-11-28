using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EfCorePerformanceBenchmark.Context.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).UseIdentityColumn();

        builder.Property(p => p.Name).HasMaxLength(ColumnLengths.Name).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(ColumnLengths.Description);
        builder.Property(p => p.DeliveredAt).HasColumnType("datetime2");

        // EF creates a non-clustered index on the FK column (IX_Products_CategoryId).
        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
