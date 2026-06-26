using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Products;

namespace SaleInZim.Application.Features.Marketplace;

public static class GetPublicShop
{
    public sealed record ProductCard(
        int Id,
        string Name,
        string? Brand,
        string? CategoryName,
        string UnitOfMeasure,
        string? ImageBlobReference,
        decimal? Price,
        int? OnHand,
        bool? InStock);

    public sealed record Response(
        int Id,
        string Name,
        string Category,
        string? City,
        string? PhysicalAddress,
        string? ContactEmail,
        string? ContactPhone,
        string? LogoBlobReference,
        IReadOnlyList<ProductCard> Products);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response?> HandleAsync(int businessId, CancellationToken ct)
        {
            var business = await db.Businesses
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == businessId && b.IsMarketplaceVisible, ct);

            if (business is null)
            {
                return null;
            }

            // Project per-product, honoring each product's show-price/show-availability flags.
            // On-hand is the sum of stock movement quantities (mirrors Inventory module 04).
            var rows = await db.Products
                .AsNoTracking()
                .Where(p => p.IsMarketplaceVisible && p.Status == ProductStatus.Active)
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Brand,
                    CategoryName = p.Category != null ? p.Category.Name : null,
                    p.UnitOfMeasure,
                    p.ImageBlobReference,
                    p.Price,
                    p.ShowPrice,
                    p.ShowAvailability,
                    OnHand = db.StockMovements.Where(m => m.ProductId == p.Id).Sum(m => m.Quantity),
                })
                .ToListAsync(ct);

            var products = rows
                .Select(p => new ProductCard(
                    p.Id,
                    p.Name,
                    p.Brand,
                    p.CategoryName,
                    p.UnitOfMeasure,
                    p.ImageBlobReference,
                    p.ShowPrice ? p.Price : null,
                    p.ShowAvailability ? p.OnHand : null,
                    // InStock is availability data — gate it the same way as OnHand so we don't
                    // leak stock status to anonymous callers when ShowAvailability is off.
                    p.ShowAvailability ? (bool?)(p.OnHand > 0) : null))
                .ToList();

            return new Response(
                business.Id,
                business.Name,
                business.Category,
                business.City,
                business.PhysicalAddress,
                business.ContactEmail,
                business.ContactPhone,
                business.LogoBlobReference,
                products);
        }
    }
}
