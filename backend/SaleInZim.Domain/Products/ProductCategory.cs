namespace SaleInZim.Domain.Products;

public sealed class ProductCategory
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
}
