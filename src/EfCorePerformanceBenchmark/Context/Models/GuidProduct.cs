namespace EfCorePerformanceBenchmark.Context.Models;

/// <summary>Same as <see cref="Product"/>, but keyed by <see cref="Guid"/> (uniqueidentifier).</summary>
public class GuidProduct
{
    public Guid Id { get; set; }

    public Guid CategoryId { get; set; }

    public GuidCategory Category { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public int StockQuantity { get; set; }

    public DateTime DeliveredAt { get; set; }

    public bool IsOnSale { get; set; }
}
