using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Products;

namespace SaleInZim.Application.Features.Marketplace;

public static class GetPublicProduct
{
    public sealed record Response(
        int Id,
        string Name,
        string? Description,
        string? Brand,
        string? CategoryName,
        string UnitOfMeasure,
        string? ImageBlobReference,
        decimal? Price,
        int? OnHand,
        bool? InStock);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response?> HandleAsync(int productId, CancellationToken ct)
        {
            // Published products are only visible publicly when the business itself is
            // marketplace-visible (single-tenant: any marketplace-visible business gates them).
            var businessVisible = await db.Businesses
                .AsNoTracking()
                .AnyAsync(b => b.IsMarketplaceVisible, ct);

            if (!businessVisible)
            {
                return null;
            }

            var row = await db.Products
                .AsNoTracking()
                .Where(p => p.Id == productId && p.IsMarketplaceVisible && p.Status == ProductStatus.Active)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Brand,
                    CategoryName = p.Category != null ? p.Category.Name : null,
                    p.UnitOfMeasure,
                    p.ImageBlobReference,
                    p.Price,
                    p.ShowPrice,
                    p.ShowAvailability,
                    OnHand = db.StockMovements.Where(m => m.ProductId == p.Id).Sum(m => m.Quantity),
                })
                .FirstOrDefaultAsync(ct);

            if (row is null)
            {
                return null;
            }

            return new Response(
                row.Id,
                row.Name,
                row.Description,
                row.Brand,
                row.CategoryName,
                row.UnitOfMeasure,
                row.ImageBlobReference,
                row.ShowPrice ? row.Price : null,
                row.ShowAvailability ? row.OnHand : null,
                // InStock is availability data — gate it the same way as OnHand so we don't
                // leak stock status to anonymous callers when ShowAvailability is off.
                row.ShowAvailability ? (bool?)(row.OnHand > 0) : null);
        }
    }
}
