using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;
using SaleInZim.Domain.Products;

namespace SaleInZim.Application.Features.Products;

public static class UpdateProduct
{
    public sealed record Request
    {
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

    public sealed record Result(Response? Response, string? Error, bool NotFound = false);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Result> HandleAsync(int id, Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null)
            {
                return new Result(null, null, NotFound: true);
            }

            if (request.CategoryId is int categoryId
                && !await db.ProductCategories.AnyAsync(c => c.Id == categoryId, ct))
            {
                return new Result(null, "The selected product category does not exist.");
            }

            product.Name = request.Name.Trim();
            product.Description = request.Description?.Trim();
            product.Brand = request.Brand?.Trim();
            product.CategoryId = request.CategoryId;
            product.Price = request.Price;
            product.UnitOfMeasure = string.IsNullOrWhiteSpace(request.UnitOfMeasure)
                ? "each"
                : request.UnitOfMeasure.Trim();
            product.Barcode = request.Barcode?.Trim();
            product.Status = request.Status;
            product.IsMarketplaceVisible = request.IsMarketplaceVisible;

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.ProductUpdated,
                UserAccountId = currentUser.UserId,
                Details = $"Updated product {product.Sku} ({product.Name}).",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            return new Result(new Response(
                product.Id, product.Sku, product.Name, product.Price, product.Status.ToString()), null);
        }
    }
}
