using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;
using SaleInZim.Domain.Products;

namespace SaleInZim.Application.Features.Products;

public static class CreateProduct
{
    public sealed record Request
    {
        [Required, MaxLength(100)]
        public required string Sku { get; init; }

        [Required, MaxLength(200)]
        public required string Name { get; init; }

        [MaxLength(4000)]
        public string? Description { get; init; }

        [MaxLength(150)]
        public string? Brand { get; init; }

        public int? CategoryId { get; init; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; init; }

        [Required, MaxLength(50)]
        public string UnitOfMeasure { get; init; } = "each";

        [MaxLength(100)]
        public string? Barcode { get; init; }

        [EnumDataType(typeof(ProductStatus))]
        public ProductStatus Status { get; init; } = ProductStatus.Active;

        public bool IsMarketplaceVisible { get; init; }
    }

    public sealed record Response(
        int Id,
        string Sku,
        string Name,
        decimal Price,
        string Status);

    public sealed record Result(Response? Response, string? Error);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Result> HandleAsync(Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var sku = request.Sku.Trim();

            if (await db.Products.AnyAsync(p => p.Sku == sku, ct))
            {
                return new Result(null, $"A product with SKU '{sku}' already exists.");
            }

            if (request.CategoryId is int categoryId
                && !await db.ProductCategories.AnyAsync(c => c.Id == categoryId, ct))
            {
                return new Result(null, "The selected product category does not exist.");
            }

            var product = new Product
            {
                Sku = sku,
                Name = request.Name.Trim(),
                Description = request.Description?.Trim(),
                Brand = request.Brand?.Trim(),
                CategoryId = request.CategoryId,
                Price = request.Price,
                UnitOfMeasure = string.IsNullOrWhiteSpace(request.UnitOfMeasure)
                    ? "each"
                    : request.UnitOfMeasure.Trim(),
                Barcode = request.Barcode?.Trim(),
                Status = request.Status,
                IsMarketplaceVisible = request.IsMarketplaceVisible,
                CreatedAtUtc = now,
            };
            db.Products.Add(product);

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.ProductCreated,
                UserAccountId = currentUser.UserId,
                Details = $"Created product {product.Sku} ({product.Name}).",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            return new Result(new Response(
                product.Id, product.Sku, product.Name, product.Price, product.Status.ToString()), null);
        }
    }
}
