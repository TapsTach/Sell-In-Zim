using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Reports;

/// <summary>
/// Current on-hand quantity and valuation across all products. On-hand is the running sum of a
/// product's stock movements; valuation is on-hand × the product's price. Read-only.
/// </summary>
public static class GetInventoryOnHandReport
{
    public sealed record Row(
        int ProductId,
        string Sku,
        string Name,
        decimal Price,
        int OnHand,
        decimal Valuation);

    public sealed record Response(IReadOnlyList<Row> Rows, decimal TotalValuation);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response> HandleAsync(CancellationToken ct)
        {
            var rows = await db.Products
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    p.Sku,
                    p.Name,
                    p.Price,
                    // On-hand = SUM of stock movements for this product (mirrors the Inventory slice;
                    // duplicated rather than referenced, per the vertical-slice sharing rule).
                    OnHand = db.StockMovements.Where(m => m.ProductId == p.Id).Sum(m => m.Quantity),
                })
                .ToListAsync(ct);

            var result = rows
                .Select(r => new Row(r.Id, r.Sku, r.Name, r.Price, r.OnHand, r.Price * r.OnHand))
                .ToList();

            return new Response(result, result.Sum(r => r.Valuation));
        }
    }
}
