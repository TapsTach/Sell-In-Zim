using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Reports;

/// <summary>
/// Renders the inventory on-hand report as a CSV byte buffer for download. Self-contained
/// aggregation, generated in-memory and streamed by the endpoint via TypedResults.File.
/// </summary>
public static class ExportInventoryOnHandCsv
{
    public sealed record Result(byte[] Content, string FileName);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Result> HandleAsync(CancellationToken ct)
        {
            var rows = await db.Products
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Sku,
                    p.Name,
                    p.Price,
                    OnHand = db.StockMovements.Where(m => m.ProductId == p.Id).Sum(m => m.Quantity),
                })
                .ToListAsync(ct);

            var csv = new CsvWriter().Row("SKU", "Name", "Price", "OnHand", "Valuation");
            decimal total = 0m;
            foreach (var r in rows)
            {
                var valuation = r.Price * r.OnHand;
                total += valuation;
                csv.Row(r.Sku, r.Name, r.Price, r.OnHand, valuation);
            }

            csv.Row("Total", string.Empty, string.Empty, string.Empty, total);

            return new Result(csv.ToBytes(), $"inventory-on-hand-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }
    }
}
