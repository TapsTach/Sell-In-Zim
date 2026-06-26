using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Inventory;

public static class GetLowStockProducts
{
    public sealed record Response(
        int ProductId,
        string Sku,
        string Name,
        int OnHand,
        int ReorderThreshold);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<List<Response>> HandleAsync(CancellationToken ct)
        {
            var rows = await db.Products
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    p.Sku,
                    p.Name,
                    p.ReorderThreshold,
                    OnHand = db.StockMovements
                        .Where(m => m.ProductId == p.Id)
                        .Sum(m => m.Quantity),
                })
                .ToListAsync(ct);

            return rows
                .Where(p => p.ReorderThreshold > 0 && p.OnHand <= p.ReorderThreshold)
                .Select(p => new Response(p.Id, p.Sku, p.Name, p.OnHand, p.ReorderThreshold))
                .ToList();
        }
    }
}
