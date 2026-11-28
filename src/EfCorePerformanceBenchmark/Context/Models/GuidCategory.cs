namespace EfCorePerformanceBenchmark.Context.Models;

/// <summary>Same as <see cref="Category"/>, but keyed by <see cref="Guid"/> (uniqueidentifier).</summary>
public class GuidCategory
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public List<GuidProduct> Products { get; set; } = [];
}
