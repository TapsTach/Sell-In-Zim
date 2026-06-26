using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Sales;

namespace SaleInZim.Application.Features.Reports;

/// <summary>
/// Breakdown of payment amounts across the payment methods over a date range. Only payments on
/// completed sales are counted. Every method appears in the response (zero-filled) for a stable shape.
/// </summary>
public static class GetSalesByPaymentMethod
{
    public sealed record Request : IValidatableObject
    {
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

    public sealed record Row(string Method, int Count, decimal Amount);

    public sealed record Response(IReadOnlyList<Row> Rows, decimal TotalAmount);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response> HandleAsync(Request request, CancellationToken ct)
        {
            var query = db.SalePayments
                .AsNoTracking()
                .Where(p => p.Sale!.Status == SaleStatus.Completed);

            if (request.From is not null)
            {
                query = query.Where(p => p.Sale!.SoldAtUtc >= request.From);
            }

            if (request.To is not null)
            {
                query = query.Where(p => p.Sale!.SoldAtUtc <= request.To);
            }

            var grouped = await query
                .GroupBy(p => p.Method)
                .Select(g => new { Method = g.Key, Count = g.Count(), Amount = g.Sum(p => p.Amount) })
                .ToListAsync(ct);

            // Zero-fill every method so the report shape is stable regardless of the data.
            var rows = Enum.GetValues<PaymentMethod>()
                .Select(method =>
                {
                    var match = grouped.FirstOrDefault(g => g.Method == method);
                    return new Row(method.ToString(), match?.Count ?? 0, match?.Amount ?? 0m);
                })
                .ToList();

            return new Response(rows, rows.Sum(r => r.Amount));
        }
    }
}
