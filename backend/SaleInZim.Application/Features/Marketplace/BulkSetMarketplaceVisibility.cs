using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;

namespace SaleInZim.Application.Features.Marketplace;

public static class BulkSetMarketplaceVisibility
{
    public sealed record Request
    {
        [Required, MinLength(1)]
        public required IReadOnlyList<int> ProductIds { get; init; }

        public bool IsMarketplaceVisible { get; init; }
    }

    public sealed record Response(int UpdatedCount, bool IsMarketplaceVisible);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Response> HandleAsync(Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var products = await db.Products
                .Where(p => request.ProductIds.Contains(p.Id))
                .ToListAsync(ct);

            foreach (var product in products)
            {
                product.IsMarketplaceVisible = request.IsMarketplaceVisible;
            }

            if (products.Count > 0)
            {
                db.AuditLog.Add(new AuditLogEntry
                {
                    EventType = AuditEventType.MarketplaceVisibilityBulkChanged,
                    UserAccountId = currentUser.UserId,
                    Details = $"Bulk set marketplace visibility to {request.IsMarketplaceVisible} "
                        + $"for {products.Count} product(s).",
                    OccurredAtUtc = now,
                });

                await db.SaveChangesAsync(ct);
            }

            return new Response(products.Count, request.IsMarketplaceVisible);
        }
    }
}
