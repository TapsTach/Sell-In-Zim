using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;
using SaleInZim.Domain.Inventory;
using SaleInZim.Domain.Sales;

namespace SaleInZim.Application.Features.Sales;

public static class ReturnSale
{
    public sealed record Response(int Id, string Number, string Status);

    public sealed record Result(Response? Response, string? Error, bool NotFound);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Result> HandleAsync(int id, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var sale = await db.Sales
                .Include(s => s.Lines)
                .FirstOrDefaultAsync(s => s.Id == id, ct);

            if (sale is null)
            {
                return new Result(null, null, NotFound: true);
            }

            if (sale.Status == SaleStatus.Returned)
            {
                return new Result(null, "This sale has already been returned.", NotFound: false);
            }

            // Restock every line with a compensating positive (Receipt) movement.
            foreach (var line in sale.Lines)
            {
                db.StockMovements.Add(new StockMovement
                {
                    ProductId = line.ProductId,
                    Type = StockMovementType.Receipt,
                    Quantity = line.Quantity,
                    Reason = $"Return of sale {sale.Number}",
                    OccurredAtUtc = now,
                    RecordedByUserId = currentUser.UserId,
                });
            }

            sale.Status = SaleStatus.Returned;

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.SaleReturned,
                UserAccountId = currentUser.UserId,
                Details = $"Returned sale {sale.Number} ({sale.Lines.Count} line(s) restocked).",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            return new Result(
                new Response(sale.Id, sale.Number, sale.Status.ToString()), null, NotFound: false);
        }
    }
}
