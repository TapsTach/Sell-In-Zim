using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Sales;

public static class GetSale
{
    public sealed record LineResponse(
        int Id,
        int ProductId,
        string ProductName,
        int Quantity,
        decimal UnitPrice,
        decimal LineTotal);

    public sealed record PaymentResponse(int Id, string Method, decimal Amount);

    public sealed record Response(
        int Id,
        string Number,
        DateTime SoldAtUtc,
        int CashierUserId,
        int? CustomerId,
        string? CustomerName,
        decimal Subtotal,
        decimal Discount,
        decimal Tax,
        decimal Total,
        string Status,
        List<LineResponse> Lines,
        List<PaymentResponse> Payments);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response?> HandleAsync(int id, CancellationToken ct) =>
            await db.Sales
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => new Response(
                    s.Id,
                    s.Number,
                    s.SoldAtUtc,
                    s.CashierUserId,
                    s.CustomerId,
                    s.Customer != null ? s.Customer.FullName : null,
                    s.Subtotal,
                    s.Discount,
                    s.Tax,
                    s.Total,
                    s.Status.ToString(),
                    s.Lines
                        .OrderBy(l => l.Id)
                        .Select(l => new LineResponse(
                            l.Id,
                            l.ProductId,
                            l.Product != null ? l.Product.Name : string.Empty,
                            l.Quantity,
                            l.UnitPrice,
                            l.LineTotal))
                        .ToList(),
                    s.Payments
                        .OrderBy(p => p.Id)
                        .Select(p => new PaymentResponse(p.Id, p.Method.ToString(), p.Amount))
                        .ToList()))
                .FirstOrDefaultAsync(ct);
    }
}
