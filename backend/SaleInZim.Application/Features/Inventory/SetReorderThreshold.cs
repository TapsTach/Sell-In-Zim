using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;

namespace SaleInZim.Application.Features.Inventory;

public static class SetReorderThreshold
{
    public sealed record Request
    {
        public int ProductId { get; init; }

        [Range(0, int.MaxValue)]
        public int ReorderThreshold { get; init; }
    }

    public sealed record Response(int ProductId, int ReorderThreshold);

    public sealed record Result(Response? Response, string? Error);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Result> HandleAsync(Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var product = await db.Products.SingleOrDefaultAsync(p => p.Id == request.ProductId, ct);
            if (product is null)
            {
                return new Result(null, "The selected product does not exist.");
            }

            product.ReorderThreshold = request.ReorderThreshold;

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.ReorderThresholdChanged,
                UserAccountId = currentUser.UserId,
                Details = $"Set reorder threshold to {request.ReorderThreshold} for product {request.ProductId}.",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            return new Result(new Response(product.Id, product.ReorderThreshold), null);
        }
    }
}
