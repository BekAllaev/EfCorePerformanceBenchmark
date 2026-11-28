using BenchmarkDotNet.Attributes;
using EfCorePerformanceBenchmark.Context;
using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;

namespace EfCorePerformanceBenchmark.Benchmarks;

/// <summary>
/// Fetching one product by primary key. The database work is tiny, so this mostly shows EF's own
/// overhead: LINQ translation (cached, but the cache lookup still walks the expression tree)
/// versus a pre-compiled query versus Find.
/// </summary>
public class CompiledQueryBenchmarks : DatabaseBenchmark
{
    private const int ProductId = 500_000;

    private static readonly Func<BenchmarkDbContext, int, Task<Product?>> GetProductById =
        EF.CompileAsyncQuery((BenchmarkDbContext db, int id) =>
            db.Products.AsNoTracking().FirstOrDefault(p => p.Id == id));

    [Benchmark(Baseline = true)]
    public async Task<Product?> Linq()
    {
        await using var db = CreateContext();
        return await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == ProductId);
    }

    [Benchmark]
    public async Task<Product?> CompiledQuery()
    {
        await using var db = CreateContext();
        return await GetProductById(db, ProductId);
    }

    /// <summary>Find always tracks; on a fresh context it goes to the database.</summary>
    [Benchmark]
    public async Task<Product?> Find()
    {
        await using var db = CreateContext();
        return await db.Products.FindAsync(ProductId);
    }
}
