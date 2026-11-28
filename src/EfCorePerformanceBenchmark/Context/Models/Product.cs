namespace EfCorePerformanceBenchmark.Context.Models;

public class Product
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    /// <summary>Quantity currently in stock.</summary>
    public int StockQuantity { get; set; }

    /// <summary>When the product was delivered to the warehouse.</summary>
    public DateTime DeliveredAt { get; set; }

    /// <summary>Whether the product is currently on sale.</summary>
    public bool IsOnSale { get; set; }
}
