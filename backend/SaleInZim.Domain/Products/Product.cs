namespace SaleInZim.Domain.Products;

public sealed class Product
{
    public int Id { get; set; }

    /// <summary>Stock keeping unit — the business's unique product identifier.</summary>
    public required string Sku { get; set; }

    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? Brand { get; set; }

    /// <summary>Optional FK to <see cref="ProductCategory"/>.</summary>
    public int? CategoryId { get; set; }
    public ProductCategory? Category { get; set; }

    public decimal Price { get; set; }

    /// <summary>e.g. "each", "kg", "litre".</summary>
    public string UnitOfMeasure { get; set; } = "each";

    public string? Barcode { get; set; }
    public string? ImageBlobReference { get; set; }

    public ProductStatus Status { get; set; }

    /// <summary>Whether this product is listed on the public marketplace (Module 07).</summary>
    public bool IsMarketplaceVisible { get; set; }

    /// <summary>Whether the product's price is shown on its public marketplace listing (Module 07).</summary>
    public bool ShowPrice { get; set; } = true;

    /// <summary>Whether stock availability is shown on the public marketplace listing (Module 07).</summary>
    public bool ShowAvailability { get; set; }

    /// <summary>Low-stock alerts fire when on-hand is at or below this; 0 disables alerts.</summary>
    public int ReorderThreshold { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
