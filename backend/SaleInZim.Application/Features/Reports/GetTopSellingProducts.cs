using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Sales;

namespace SaleInZim.Application.Features.Reports;

/// <summary>
/// Products ranked by quantity sold or revenue over a date range. Aggregates line items of
/// completed sales only. Read-only.
/// </summary>
public static class GetTopSellingProducts
{
    public enum RankBy
    {
        Quantity = 1,
        Revenue = 2,
    }

    public sealed record Request : IValidatableObject
    {
        [EnumDataType(typeof(RankBy))]
        public RankBy RankBy { get; init; } = RankBy.Quantity;

        [Range(1, 100)]
        public int Top { get; init; } = 10;

        public DateTime? From { get; init; }
        public DateTime? To { get; init; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (From is not null && To is not null && To < From)
            {
                yield return new ValidationResult("'to' must not be earlier than 'from'.", [nameof(To)]);
            }
        }
    }

    public sealed record Row(
        int ProductId,
        string Sku,
        string Name,
        int QuantitySold,
        decimal Revenue);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<List<Row>> HandleAsync(Request request, CancellationToken ct)
        {
            var query = db.SaleLineItems
                .AsNoTracking()
                .Where(li => li.Sale!.Status == SaleStatus.Completed);

            if (request.From is not null)
            {
                query = query.Where(li => li.Sale!.SoldAtUtc >= request.From);
            }

            if (request.To is not null)
            {
                query = query.Where(li => li.Sale!.SoldAtUtc <= request.To);
            }

            // Aggregate per product with a scalar GroupBy key (ProductId only). Composite keys and
            // GroupBy+OrderBy+Take chains don't translate on every provider (Sqlite in tests), so the
            // ordering, top-N trim, and the product-name join are all done in memory afterwards.
            var totals = await query
                .GroupBy(li => li.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    QuantitySold = g.Sum(li => li.Quantity),
                    Revenue = g.Sum(li => li.LineTotal),
                })
                .ToListAsync(ct);

            if (totals.Count == 0)
            {
                return [];
            }

            var ids = totals.Select(t => t.ProductId).ToList();
            var names = await db.Products
                .AsNoTracking()
                .Where(p => ids.Contains(p.Id))
                .Select(p => new { p.Id, p.Sku, p.Name })
                .ToListAsync(ct);

            var rows = totals
                .Select(t =>
                {
                    var product = names.First(n => n.Id == t.ProductId);
                    return new Row(t.ProductId, product.Sku, product.Name, t.QuantitySold, t.Revenue);
                });

            rows = request.RankBy == RankBy.Revenue
                ? rows.OrderByDescending(r => r.Revenue).ThenByDescending(r => r.QuantitySold)
                : rows.OrderByDescending(r => r.QuantitySold).ThenByDescending(r => r.Revenue);

            return rows.Take(request.Top).ToList();
        }
    }
}
