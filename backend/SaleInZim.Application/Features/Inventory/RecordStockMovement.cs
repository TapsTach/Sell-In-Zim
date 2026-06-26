using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;
using SaleInZim.Domain.Inventory;

namespace SaleInZim.Application.Features.Inventory;

public static class RecordStockMovement
{
    public sealed record Request
    {
        public int ProductId { get; init; }

        [Required, EnumDataType(typeof(StockMovementType))]
        public StockMovementType Type { get; init; }

        public int Quantity { get; init; }

        [MaxLength(500)]
        public string? Reason { get; init; }
    }

    public sealed record Response(
        int Id,
        int ProductId,
        string Type,
        int Quantity,
        string? Reason,
        DateTime OccurredAtUtc,
        int OnHand);

    public sealed record Result(Response? Response, string? Error);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Result> HandleAsync(Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            if (!await db.Products.AnyAsync(p => p.Id == request.ProductId, ct))
            {
                return new Result(null, "The selected product does not exist.");
            }

            if (request.Quantity == 0)
            {
                return new Result(null, "Quantity must not be zero.");
            }

            switch (request.Type)
            {
                case StockMovementType.Receipt or StockMovementType.Opening when request.Quantity < 0:
                    return new Result(null, "Receipt/Opening quantity must be positive.");
                case StockMovementType.Issue when request.Quantity > 0:
                    return new Result(null, "Issue quantity must be negative.");
            }

            // Read-then-write on-hand check: concurrent movements can race past this guard and drive
            // stock negative. Not guarded against in the single-cashier MVP (Phase-2 concern).
            var currentOnHand = await db.StockMovements
                .Where(m => m.ProductId == request.ProductId)
                .SumAsync(m => m.Quantity, ct);

            if (currentOnHand + request.Quantity < 0)
            {
                return new Result(null, "This movement would drive on-hand stock negative.");
            }

            var movement = new StockMovement
            {
                ProductId = request.ProductId,
                Type = request.Type,
                Quantity = request.Quantity,
                Reason = request.Reason?.Trim(),
                OccurredAtUtc = now,
                RecordedByUserId = currentUser.UserId,
            };
            db.StockMovements.Add(movement);

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.StockMovementRecorded,
                UserAccountId = currentUser.UserId,
                Details = $"Recorded {request.Type} of {request.Quantity} for product {request.ProductId}.",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            return new Result(new Response(
                movement.Id,
                movement.ProductId,
                movement.Type.ToString(),
                movement.Quantity,
                movement.Reason,
                movement.OccurredAtUtc,
                currentOnHand + request.Quantity), null);
        }
    }
}
