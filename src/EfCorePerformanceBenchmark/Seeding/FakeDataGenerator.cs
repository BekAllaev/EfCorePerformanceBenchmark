using Bogus;

namespace EfCorePerformanceBenchmark.Seeding;

public sealed record CategoryData(string Name, string Description);

public sealed record ProductData(string Name, string Description, int StockQuantity, DateTime DeliveredAt, bool IsOnSale);

/// <summary>
/// Generates key-less fake rows with Bogus. The same rows are written to both the int-key and the
/// Guid-key tables, so the only difference between them is the key type.
/// </summary>
public sealed class FakeDataGenerator
{
    private readonly Faker<CategoryData> _categoryFaker;
    private readonly Faker<ProductData> _productFaker;

    public FakeDataGenerator(int seed = SeedSettings.RandomSeed)
    {
        _categoryFaker = new Faker<CategoryData>()
            .UseSeed(seed)
            .CustomInstantiator(f => new CategoryData(
                Name: $"{f.Commerce.Department()} {f.Commerce.ProductAdjective()}",
                Description: f.Lorem.Sentence(10, 10)));

        _productFaker = new Faker<ProductData>()
            .UseSeed(seed + 1)
            .CustomInstantiator(f => new ProductData(
                Name: f.Commerce.ProductName(),
                Description: f.Commerce.ProductDescription(),
                StockQuantity: f.Random.Int(0, 5_000),
                DeliveredAt: f.Date.Past(2, SeedSettings.ReferenceDate),
                IsOnSale: f.Random.Bool(0.7f)));
    }

    public List<CategoryData> GenerateCategories(int count) => _categoryFaker.Generate(count);

    public List<ProductData> GenerateProducts(int count) => _productFaker.Generate(count);
}
