using BenchmarkDotNet.Attributes;
using EfCorePerformanceBenchmark.Context.Models;
using Microsoft.EntityFrameworkCore;

namespace EfCorePerformanceBenchmark.Benchmarks;

/// <summary>
/// Loading categories together with their products: full entities via Include (single or split query)
/// versus a projection that selects only the columns that are needed.
/// </summary>
public class LoadingBenchmarks : DatabaseBenchmark
{
    public sealed record ProductDto(int Id, string Name, int StockQuantity);

    public sealed record CategoryDto(int Id, string Name, List<ProductDto> Products);

    /// <summary>How many categories (x 10,000 products) to load.</summary>
    [Params(1, 10)]
    public int Categories;

    /// <summary>One SQL query with a JOIN; category columns repeat on every product row.</summary>
    [Benchmark(Baseline = true)]
    public async Task<List<Category>> Include()
    {
        await using var db = CreateContext();
        return await db.Categories
            .AsNoTracking()
            .Where(c => c.Id <= Categories)
            .Include(c => c.Products)
            .ToListAsync();
    }

    /// <summary>One query for categories and one for products: no duplicated data, one extra round trip.</summary>
    [Benchmark]
    public async Task<List<Category>> IncludeSplitQuery()
    {
        await using var db = CreateContext();
        return await db.Categories
            .AsNoTracking()
            .Where(c => c.Id <= Categories)
            .Include(c => c.Products)
            .AsSplitQuery()
            .ToListAsync();
    }

    /// <summary>Only three product columns: no Description (the widest column).</summary>
    [Benchmark]
    public async Task<List<CategoryDto>> Projection()
    {
        await using var db = CreateContext();
        return await db.Categories
            .Where(c => c.Id <= Categories)
            .Select(c => new CategoryDto(
                c.Id,
                c.Name,
                c.Products.Select(p => new ProductDto(p.Id, p.Name, p.StockQuantity)).ToList()))
            .ToListAsync();
    }
}
