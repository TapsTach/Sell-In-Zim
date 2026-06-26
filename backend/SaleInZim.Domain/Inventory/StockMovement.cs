using SaleInZim.Domain.Products;

namespace SaleInZim.Domain.Inventory;

public sealed class StockMovement
{
    public int Id { get; set; }

    /// <summary>FK to the <see cref="Product"/> this movement affects.</summary>
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public StockMovementType Type { get; set; }

    /// <summary>Signed quantity: positive for receipts/opening, negative for issues.</summary>
    public int Quantity { get; set; }

    public string? Reason { get; set; }

    public DateTime OccurredAtUtc { get; set; }

    public int RecordedByUserId { get; set; }
}
