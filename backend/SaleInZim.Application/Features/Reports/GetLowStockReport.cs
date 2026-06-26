using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Reports;

/// <summary>
/// Products at or below their reorder threshold (threshold &gt; 0 only — zero disables alerts).
/// Low-stock logic is duplicated from the Inventory slice rather than referenced, per the
/// vertical-slice "prefer duplication over premature abstraction" rule. Read-only.
/// </summary>
public static class GetLowStockReport
{
    public sealed record Row(
        int ProductId,
        string Sku,
        string Name,
        int OnHand,
        int ReorderThreshold);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<List<Row>> HandleAsync(CancellationToken ct)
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
                    OnHand = db.StockMovements.Where(m => m.ProductId == p.Id).Sum(m => m.Quantity),
                })
                .ToListAsync(ct);

            return rows
                .Where(p => p.ReorderThreshold > 0 && p.OnHand <= p.ReorderThreshold)
                .Select(p => new Row(p.Id, p.Sku, p.Name, p.OnHand, p.ReorderThreshold))
                .ToList();
        }
    }
}
