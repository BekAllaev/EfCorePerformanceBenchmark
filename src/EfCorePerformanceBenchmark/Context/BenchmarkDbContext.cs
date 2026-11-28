using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;

namespace EfCorePerformanceBenchmark.Context;

public class BenchmarkDbContext(DbContextOptions<BenchmarkDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<GuidCategory> GuidCategories => Set<GuidCategory>();

    public DbSet<GuidProduct> GuidProducts => Set<GuidProduct>();

    /// <summary>Options for the configured SQL Server database.</summary>
    public static DbContextOptions<BenchmarkDbContext> CreateOptions(string? connectionString = null) =>
        new DbContextOptionsBuilder<BenchmarkDbContext>()
            .UseSqlServer(connectionString ?? DatabaseSettings.ConnectionString)
            .Options;

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BenchmarkDbContext).Assembly);
}
