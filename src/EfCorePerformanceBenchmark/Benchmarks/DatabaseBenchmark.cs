using BenchmarkDotNet.Attributes;
using EfCorePerformanceBenchmark.Context;
using EfCorePerformanceBenchmark.Seeding;
using Microsoft.EntityFrameworkCore;

namespace EfCorePerformanceBenchmark.Benchmarks;

/// <summary>
/// Base class for all benchmarks that hit the database.
/// <para>
/// Each benchmark method creates its own <see cref="BenchmarkDbContext"/>, the way a web request would.
/// Creating a context is cheap compared to a round trip to SQL Server, and it is the same for every
/// method, so it does not distort comparisons. It also keeps change-tracker state from leaking
/// between invocations.
/// </para>
/// </summary>
[MemoryDiagnoser]
public abstract class DatabaseBenchmark
{
    private DbContextOptions<BenchmarkDbContext> _options = null!;

    protected BenchmarkDbContext CreateContext() => new(_options);

    /// <summary>Runs once before all measurements of a class.</summary>
    [GlobalSetup]
    public void PrepareDatabase()
    {
        _options = BenchmarkDbContext.CreateOptions();

        using var db = CreateContext();
        var products = db.Products.Count();
        var guidProducts = db.GuidProducts.Count();
        if (products < SeedSettings.TotalProducts || guidProducts < SeedSettings.TotalProducts)
        {
            throw new InvalidOperationException(
                $"The database is not seeded (Products: {products:N0}, GuidProducts: {guidProducts:N0}, " +
                $"expected {SeedSettings.TotalProducts:N0}). Run 'dotnet run -c Release -- setup' first.");
        }

        OnGlobalSetup();
    }

    /// <summary>Override to prepare benchmark-specific data once, outside of the measurements.</summary>
    protected virtual void OnGlobalSetup()
    {
    }
}
