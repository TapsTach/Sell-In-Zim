using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Sales;

namespace SaleInZim.Application.Features.Reports;

/// <summary>
/// Renders the sales report as a CSV byte buffer for download. Self-contained (re-runs its own
/// aggregation rather than referencing the read slice's handler, per the vertical-slice rule).
/// Generated in-memory and streamed by the endpoint via TypedResults.File — no blob-storage
/// round-trip and no export-history aggregate (deferred per the MVP scope). PDF export is deferred.
/// </summary>
public static class ExportSalesReportCsv
{
    public sealed record Result(byte[] Content, string FileName);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Result> HandleAsync(GetSalesReport.Request request, CancellationToken ct)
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

            var rows = await query
                .Select(s => new { s.SoldAtUtc, Gross = s.Subtotal, s.Discount, s.Tax, Net = s.Total })
                .ToListAsync(ct);

            var buckets = rows
                .GroupBy(r => BucketKey(r.SoldAtUtc, request.Period))
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    Period = g.Key,
                    Count = g.Count(),
                    Gross = g.Sum(r => r.Gross),
                    Discount = g.Sum(r => r.Discount),
                    Tax = g.Sum(r => r.Tax),
                    Net = g.Sum(r => r.Net),
                })
                .ToList();

            var csv = new CsvWriter().Row("Period", "Count", "Gross", "Discount", "Tax", "Net");
            foreach (var b in buckets)
            {
                csv.Row(b.Period, b.Count, b.Gross, b.Discount, b.Tax, b.Net);
            }

            csv.Row(
                "Total",
                rows.Count,
                rows.Sum(r => r.Gross),
                rows.Sum(r => r.Discount),
                rows.Sum(r => r.Tax),
                rows.Sum(r => r.Net));

            return new Result(csv.ToBytes(), $"sales-report-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }

        private static string BucketKey(DateTime soldAtUtc, GetSalesReport.Period period) => period switch
        {
            GetSalesReport.Period.Monthly => soldAtUtc.ToString("yyyy-MM"),
            GetSalesReport.Period.Weekly => IsoWeekKey(soldAtUtc),
            _ => soldAtUtc.ToString("yyyy-MM-dd"),
        };

        private static string IsoWeekKey(DateTime date)
        {
            var week = ISOWeek.GetWeekOfYear(date);
            var year = ISOWeek.GetYear(date);
            return $"{year:D4}-W{week:D2}";
        }
    }
}
