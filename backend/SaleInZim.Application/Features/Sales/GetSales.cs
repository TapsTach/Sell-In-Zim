using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Sales;

namespace SaleInZim.Application.Features.Sales;

public static class GetSales
{
    public sealed record Response(
        int Id,
        string Number,
        DateTime SoldAtUtc,
        int CashierUserId,
        int? CustomerId,
        string? CustomerName,
        decimal Total,
        string Status);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<List<Response>> HandleAsync(
            DateTime? from, DateTime? to, int? customerId, SaleStatus? status, CancellationToken ct)
        {
            var query = db.Sales.AsNoTracking();

            if (from is not null)
            {
                query = query.Where(s => s.SoldAtUtc >= from);
            }

            if (to is not null)
            {
                query = query.Where(s => s.SoldAtUtc <= to);
            }

            if (customerId is not null)
            {
                query = query.Where(s => s.CustomerId == customerId);
            }

            if (status is not null)
            {
                query = query.Where(s => s.Status == status);
            }

            return await query
                .OrderByDescending(s => s.SoldAtUtc)
                .ThenByDescending(s => s.Id)
                .Select(s => new Response(
                    s.Id,
                    s.Number,
                    s.SoldAtUtc,
                    s.CashierUserId,
                    s.CustomerId,
                    s.Customer != null ? s.Customer.FullName : null,
                    s.Total,
                    s.Status.ToString()))
                .ToListAsync(ct);
        }
    }
}
