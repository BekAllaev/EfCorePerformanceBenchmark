using BenchmarkDotNet.Attributes;
using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;

namespace EfCorePerformanceBenchmark.Benchmarks;

/// <summary>
/// Cost of the change tracker: load all 10,000 products of one category.
/// Tracking creates a snapshot and an identity-map entry for every entity; read-only queries do not need that.
/// </summary>
public class TrackingBenchmarks : DatabaseBenchmark
{
    private const int CategoryId = 50;

    [Benchmark(Baseline = true)]
    public async Task<List<Product>> Tracking()
    {
        await using var db = CreateContext();
        return await db.Products
            .Where(p => p.CategoryId == CategoryId)
            .ToListAsync();
    }

    [Benchmark]
    public async Task<List<Product>> NoTracking()
    {
        await using var db = CreateContext();
        return await db.Products
            .AsNoTracking()
            .Where(p => p.CategoryId == CategoryId)
            .ToListAsync();
    }

    /// <summary>No change tracking, but the same row still maps to the same instance (matters with Include).</summary>
    [Benchmark]
    public async Task<List<Product>> NoTrackingWithIdentityResolution()
    {
        await using var db = CreateContext();
        return await db.Products
            .AsNoTrackingWithIdentityResolution()
            .Where(p => p.CategoryId == CategoryId)
            .ToListAsync();
    }
}
