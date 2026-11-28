using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EfCorePerformanceBenchmark.Context.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).UseIdentityColumn();

        builder.Property(c => c.Name).HasMaxLength(ColumnLengths.Name).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(ColumnLengths.Description);
    }
}
