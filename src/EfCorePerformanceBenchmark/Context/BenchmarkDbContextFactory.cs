using Microsoft.EntityFrameworkCore.Design;

namespace EfCorePerformanceBenchmark.Context;

/// <summary>Used by the <c>dotnet ef</c> tooling (migrations add, database update, ...).</summary>
public class BenchmarkDbContextFactory : IDesignTimeDbContextFactory<BenchmarkDbContext>
{
    public BenchmarkDbContext CreateDbContext(string[] args) => new(BenchmarkDbContext.CreateOptions());
}
