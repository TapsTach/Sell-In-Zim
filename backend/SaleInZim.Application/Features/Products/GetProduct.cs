using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Products;

public static class GetProduct
{
    public sealed record Response(
        int Id,
        string Sku,
        string Name,
        string? Description,
        string? Brand,
        int? CategoryId,
        string? CategoryName,
        decimal Price,
        string UnitOfMeasure,
        string? Barcode,
        string? ImageBlobReference,
        string Status,
        bool IsMarketplaceVisible,
        DateTime CreatedAtUtc);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response?> HandleAsync(int id, CancellationToken ct) =>
            await db.Products
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new Response(
                    p.Id,
                    p.Sku,
                    p.Name,
                    p.Description,
                    p.Brand,
                    p.CategoryId,
                    p.Category != null ? p.Category.Name : null,
                    p.Price,
                    p.UnitOfMeasure,
                    p.Barcode,
                    p.ImageBlobReference,
                    p.Status.ToString(),
                    p.IsMarketplaceVisible,
                    p.CreatedAtUtc))
                .FirstOrDefaultAsync(ct);
    }
}
