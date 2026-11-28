using BenchmarkDotNet.Attributes;
using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;

namespace EfCorePerformanceBenchmark.Benchmarks;

/// <summary>
/// Offset paging (Skip/Take → OFFSET/FETCH) versus keyset paging (WHERE Id > last seen Id).
/// SQL Server still has to read and discard every skipped row with OFFSET, so it gets slower
/// the deeper the page; keyset paging seeks straight to the position in the index.
/// </summary>
public class PagingBenchmarks : DatabaseBenchmark
{
    private const int PageSize = 100;

    /// <summary>Page 9,000 starts at row 899,901, near the end of the 1,000,000-row table.</summary>
    [Params(1, 1_000, 9_000)]
    public int Page;

    [Benchmark(Baseline = true)]
    public async Task<List<Product>> Offset()
    {
        await using var db = CreateContext();
        return await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Skip((Page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();
    }

    [Benchmark]
    public async Task<List<Product>> Keyset()
    {
        // The client remembers the last Id of the previous page. Seeded Ids are contiguous (1..1,000,000),
        // so it can be computed here.
        var lastSeenId = (Page - 1) * PageSize;

        await using var db = CreateContext();
        return await db.Products
            .AsNoTracking()
            .Where(p => p.Id > lastSeenId)
            .OrderBy(p => p.Id)
            .Take(PageSize)
            .ToListAsync();
    }
}
