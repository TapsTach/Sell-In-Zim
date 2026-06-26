using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Products;

namespace SaleInZim.Application.Features.Marketplace;

public static class GetMarketplaceControls
{
    public sealed record Response(
        int Id,
        string Sku,
        string Name,
        string? Brand,
        string? CategoryName,
        decimal Price,
        string UnitOfMeasure,
        string Status,
        bool IsMarketplaceVisible,
        bool ShowPrice,
        bool ShowAvailability);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        /// <param name="status">Optional status filter; when null, all statuses are returned.</param>
        public async Task<List<Response>> HandleAsync(
            string? search, ProductStatus? status, CancellationToken ct)
        {
            var query = db.Products.AsNoTracking();

            if (status is not null)
            {
                query = query.Where(p => p.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.Name.Contains(search)
                    || p.Sku.Contains(search)
                    || (p.Barcode != null && p.Barcode.Contains(search)));
            }

            return await query
                .OrderBy(p => p.Name)
                .Select(p => new Response(
                    p.Id,
                    p.Sku,
                    p.Name,
                    p.Brand,
                    p.Category != null ? p.Category.Name : null,
                    p.Price,
                    p.UnitOfMeasure,
                    p.Status.ToString(),
                    p.IsMarketplaceVisible,
                    p.ShowPrice,
                    p.ShowAvailability))
                .ToListAsync(ct);
        }
    }
}
