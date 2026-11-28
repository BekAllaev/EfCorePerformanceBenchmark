namespace EfCorePerformanceBenchmark.Seeding;

public static class SeedSettings
{
    public const int CategoryCount = 100;

    public const int ProductsPerCategory = 10_000;

    public const int TotalProducts = CategoryCount * ProductsPerCategory;

    /// <summary>Bogus seed: every run produces exactly the same data, so results are comparable.</summary>
    public const int RandomSeed = 42;

    /// <summary>Fixed "now" for generated dates, otherwise Bogus would use <see cref="DateTime.Now"/>.</summary>
    public static readonly DateTime ReferenceDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
}
