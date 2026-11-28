using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EfCorePerformanceBenchmark.Context.Configurations;

public class GuidCategoryConfiguration : IEntityTypeConfiguration<GuidCategory>
{
    public void Configure(EntityTypeBuilder<GuidCategory> builder)
    {
        builder.ToTable("GuidCategories");

        // Clustered PK on uniqueidentifier. When the key is not set explicitly, EF generates it on the
        // client with SequentialGuidValueGenerator, which is ordered the way SQL Server sorts Guids.
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(ColumnLengths.Name).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(ColumnLengths.Description);
    }
}
