using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Products;

namespace SaleInZim.Application.Features.Marketplace;

public static class SearchMarketplace
{
    public sealed record Response(
        int Id,
        string Name,
        string? Brand,
        string? CategoryName,
        string UnitOfMeasure,
        string? ImageBlobReference,
        decimal? Price,
        int? OnHand,
        bool? InStock);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<List<Response>> HandleAsync(string? search, CancellationToken ct)
        {
            // Discovery surface: all published products across marketplace-visible businesses.
            // Single-tenant — gate the whole catalog on at least one visible business.
            var businessVisible = await db.Businesses
                .AsNoTracking()
                .AnyAsync(b => b.IsMarketplaceVisible, ct);

            if (!businessVisible)
            {
                return [];
            }

            var query = db.Products.AsNoTracking()
                .Where(p => p.IsMarketplaceVisible && p.Status == ProductStatus.Active);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.Name.Contains(search)
                    || (p.Brand != null && p.Brand.Contains(search)));
            }

            var rows = await query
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

            return rows
                .Select(p => new Response(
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
        }
    }
}
