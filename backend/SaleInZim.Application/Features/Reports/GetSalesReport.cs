using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Sales;

namespace SaleInZim.Application.Features.Reports;

/// <summary>
/// Sales totals over a period, bucketed Daily/Weekly/Monthly. Read-only aggregation over
/// completed sales — Returned sales are excluded so figures reflect realised revenue.
/// </summary>
public static class GetSalesReport
{
    public enum Period
    {
        Daily = 1,
        Weekly = 2,
        Monthly = 3,
    }

    public sealed record Request : IValidatableObject
    {
        [EnumDataType(typeof(Period))]
        public Period Period { get; init; } = Period.Daily;

        /// <summary>Inclusive lower bound (UTC). When null, no lower bound is applied.</summary>
        public DateTime? From { get; init; }

        /// <summary>Inclusive upper bound (UTC). When null, no upper bound is applied.</summary>
        public DateTime? To { get; init; }

        // Cross-field rule: the range must not be inverted. Open-ended ranges are valid.
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (From is not null && To is not null && To < From)
            {
                yield return new ValidationResult("'to' must not be earlier than 'from'.", [nameof(To)]);
            }
        }
    }

    /// <summary>A single time bucket and its totals.</summary>
    public sealed record Bucket(
        string Period,
        int Count,
        decimal Gross,
        decimal Discount,
        decimal Tax,
        decimal Net);

    public sealed record Response(
        IReadOnlyList<Bucket> Buckets,
        int TotalCount,
        decimal TotalGross,
        decimal TotalDiscount,
        decimal TotalTax,
        decimal TotalNet);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response> HandleAsync(Request request, CancellationToken ct)
        {
            var query = db.Sales.AsNoTracking().Where(s => s.Status == SaleStatus.Completed);

            if (request.From is not null)
            {
                query = query.Where(s => s.SoldAtUtc >= request.From);
            }

            if (request.To is not null)
            {
                query = query.Where(s => s.SoldAtUtc <= request.To);
            }

            // Pull the minimal columns; bucketing is done in memory so the same code works across
            // providers (Sqlite in tests, MySQL in production) without translatable date arithmetic.
            var rows = await query
                .Select(s => new
                {
                    s.SoldAtUtc,
                    Gross = s.Subtotal,
                    s.Discount,
                    s.Tax,
                    Net = s.Total,
                })
                .ToListAsync(ct);

            var buckets = rows
                .GroupBy(r => BucketKey(r.SoldAtUtc, request.Period))
                .OrderBy(g => g.Key)
                .Select(g => new Bucket(
                    g.Key,
                    g.Count(),
                    g.Sum(r => r.Gross),
                    g.Sum(r => r.Discount),
                    g.Sum(r => r.Tax),
                    g.Sum(r => r.Net)))
                .ToList();

            return new Response(
                buckets,
                rows.Count,
                rows.Sum(r => r.Gross),
                rows.Sum(r => r.Discount),
                rows.Sum(r => r.Tax),
                rows.Sum(r => r.Net));
        }

        /// <summary>Stable, sortable bucket label for the requested period.</summary>
        private static string BucketKey(DateTime soldAtUtc, Period period) => period switch
        {
            Period.Monthly => soldAtUtc.ToString("yyyy-MM"),
            Period.Weekly => IsoWeekKey(soldAtUtc),
            _ => soldAtUtc.ToString("yyyy-MM-dd"),
        };

        private static string IsoWeekKey(DateTime date)
        {
            var week = System.Globalization.ISOWeek.GetWeekOfYear(date);
            var year = System.Globalization.ISOWeek.GetYear(date);
            return $"{year:D4}-W{week:D2}";
        }
    }
}
