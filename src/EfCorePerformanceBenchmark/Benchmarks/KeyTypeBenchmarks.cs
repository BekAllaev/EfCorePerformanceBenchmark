using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Microsoft.EntityFrameworkCore;

namespace EfCorePerformanceBenchmark.Benchmarks;

/// <summary>
/// The same read queries on the int-key tables (Products/Categories) and on the Guid-key tables
/// (GuidProducts/GuidCategories). Both contain identical rows, so the only difference is the key:
/// 4 bytes (int) vs 16 bytes (uniqueidentifier) in the clustered index, in the FK column and in
/// every non-clustered index (they all carry the clustered key).
/// <para>Results are grouped by category; each category has its own int baseline.</para>
/// </summary>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class KeyTypeBenchmarks : DatabaseBenchmark
{
    public sealed record CategorySummary(string Name, int Products, int TotalStock);

    private const int IntProductId = 500_000;
    private const int IntCategoryId = 50;

    private Guid _guidProductId;
    private Guid _guidCategoryId;

    protected override void OnGlobalSetup()
    {
        // Pick the Guid rows at the same position as the int ones. SQL Server orders uniqueidentifier
        // its own way, and the seeded Guids are sequential in that order, so position N in the Guid
        // table is the same row as Id N in the int table.
        using var db = CreateContext();
        _guidProductId = db.GuidProducts.OrderBy(p => p.Id).Skip(IntProductId - 1).Select(p => p.Id).First();
        _guidCategoryId = db.GuidCategories.OrderBy(c => c.Id).Skip(IntCategoryId - 1).Select(c => c.Id).First();
    }

    // Lookup by primary key (clustered index seek)

    [Benchmark(Baseline = true), BenchmarkCategory("GetById")]
    public async Task<object?> GetById_Int()
    {
        await using var db = CreateContext();
        return await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == IntProductId);
    }

    [Benchmark, BenchmarkCategory("GetById")]
    public async Task<object?> GetById_Guid()
    {
        await using var db = CreateContext();
        return await db.GuidProducts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == _guidProductId);
    }

    // Filter by foreign key: non-clustered index seek plus key lookups for 10,000 rows

    [Benchmark(Baseline = true), BenchmarkCategory("ByCategory")]
    public async Task<int> ByCategory_Int()
    {
        await using var db = CreateContext();
        var products = await db.Products.AsNoTracking().Where(p => p.CategoryId == IntCategoryId).ToListAsync();
        return products.Count;
    }

    [Benchmark, BenchmarkCategory("ByCategory")]
    public async Task<int> ByCategory_Guid()
    {
        await using var db = CreateContext();
        var products = await db.GuidProducts.AsNoTracking().Where(p => p.CategoryId == _guidCategoryId).ToListAsync();
        return products.Count;
    }

    // JOIN + GROUP BY (on the key) over the whole 1,000,000-row table

    [Benchmark(Baseline = true), BenchmarkCategory("JoinAggregate")]
    public async Task<List<CategorySummary>> JoinAggregate_Int()
    {
        await using var db = CreateContext();
        return await db.Products
            .GroupBy(p => new { p.CategoryId, p.Category.Name })
            .Select(g => new CategorySummary(g.Key.Name, g.Count(), g.Sum(p => p.StockQuantity)))
            .ToListAsync();
    }

    [Benchmark, BenchmarkCategory("JoinAggregate")]
    public async Task<List<CategorySummary>> JoinAggregate_Guid()
    {
        await using var db = CreateContext();
        return await db.GuidProducts
            .GroupBy(p => new { p.CategoryId, p.Category.Name })
            .Select(g => new CategorySummary(g.Key.Name, g.Count(), g.Sum(p => p.StockQuantity)))
            .ToListAsync();
    }
}
