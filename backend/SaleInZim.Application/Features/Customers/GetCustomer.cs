using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Customers;

public static class GetCustomer
{
    /// <summary>A single past sale attached to this customer (projected from Sales — Module 05).</summary>
    public sealed record PurchaseHistoryEntry(
        int SaleId,
        string Number,
        DateTime SoldAtUtc,
        decimal Total);

    public sealed record Response(
        int Id,
        string FullName,
        string? Phone,
        string? Email,
        string? Address,
        string? Notes,
        bool IsCreditCustomer,
        DateTime CreatedAtUtc,
        IReadOnlyList<PurchaseHistoryEntry> PurchaseHistory);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response?> HandleAsync(int id, CancellationToken ct)
        {
            var customer = await db.Customers
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(c => new
                {
                    c.Id,
                    c.FullName,
                    c.Phone,
                    c.Email,
                    c.Address,
                    c.Notes,
                    c.IsCreditCustomer,
                    c.CreatedAtUtc,
                })
                .FirstOrDefaultAsync(ct);

            if (customer is null)
            {
                return null;
            }

            // Purchase history projected from Sales (Module 05), most recent first.
            var purchaseHistory = await db.Sales
                .AsNoTracking()
                .Where(s => s.CustomerId == id)
                .OrderByDescending(s => s.SoldAtUtc)
                .ThenByDescending(s => s.Id)
                .Select(s => new PurchaseHistoryEntry(s.Id, s.Number, s.SoldAtUtc, s.Total))
                .ToListAsync(ct);

            return new Response(
                customer.Id,
                customer.FullName,
                customer.Phone,
                customer.Email,
                customer.Address,
                customer.Notes,
                customer.IsCreditCustomer,
                customer.CreatedAtUtc,
                purchaseHistory);
        }
    }
}
