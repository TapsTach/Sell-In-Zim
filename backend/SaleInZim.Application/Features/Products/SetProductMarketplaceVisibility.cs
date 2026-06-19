using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;

namespace SaleInZim.Application.Features.Products;

public static class SetProductMarketplaceVisibility
{
    public sealed record Request(bool IsMarketplaceVisible);

    public sealed record Response(int Id, bool IsMarketplaceVisible);

    public sealed record Result(Response? Response, bool NotFound = false);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Result> HandleAsync(int id, Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null)
            {
                return new Result(null, NotFound: true);
            }

            product.IsMarketplaceVisible = request.IsMarketplaceVisible;

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.ProductMarketplaceVisibilityChanged,
                UserAccountId = currentUser.UserId,
                Details = $"Set product {product.Sku} marketplace visibility to {request.IsMarketplaceVisible}.",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            return new Result(new Response(product.Id, product.IsMarketplaceVisible));
        }
    }
}
