using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Customers;

public static class GetCustomers
{
    public sealed record Response(
        int Id,
        string FullName,
        string? Phone,
        string? Email,
        bool IsCreditCustomer);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<List<Response>> HandleAsync(string? search, CancellationToken ct)
        {
            var query = db.Customers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(c =>
                    c.FullName.Contains(search)
                    || (c.Phone != null && c.Phone.Contains(search))
                    || (c.Email != null && c.Email.Contains(search)));
            }

            return await query
                .OrderBy(c => c.FullName)
                .Select(c => new Response(
                    c.Id,
                    c.FullName,
                    c.Phone,
                    c.Email,
                    c.IsCreditCustomer))
                .ToListAsync(ct);
        }
    }
}
