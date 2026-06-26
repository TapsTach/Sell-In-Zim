using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Application.Features.Inventory;

public static class GetProductStock
{
    public sealed record Movement(
        int Id,
        string Type,
        int Quantity,
        string? Reason,
        DateTime OccurredAtUtc,
        int RecordedByUserId);

    public sealed record Response(
        int ProductId,
        string Sku,
        string Name,
        int OnHand,
        int ReorderThreshold,
        bool IsLowStock,
        List<Movement> Movements);

    public sealed class Handler(ISaleInZimDbContext db)
    {
        public async Task<Response?> HandleAsync(int productId, CancellationToken ct)
        {
            var product = await db.Products
                .AsNoTracking()
                .Where(p => p.Id == productId)
                .Select(p => new { p.Id, p.Sku, p.Name, p.ReorderThreshold })
                .SingleOrDefaultAsync(ct);

            if (product is null)
            {
                return null;
            }

            var movements = await db.StockMovements
                .AsNoTracking()
                .Where(m => m.ProductId == productId)
                .OrderByDescending(m => m.OccurredAtUtc)
                .ThenByDescending(m => m.Id)
                .Select(m => new Movement(
                    m.Id,
                    m.Type.ToString(),
                    m.Quantity,
                    m.Reason,
                    m.OccurredAtUtc,
                    m.RecordedByUserId))
                .ToListAsync(ct);

            var onHand = movements.Sum(m => m.Quantity);
            var isLowStock = product.ReorderThreshold > 0 && onHand <= product.ReorderThreshold;

            return new Response(
                product.Id,
                product.Sku,
                product.Name,
                onHand,
                product.ReorderThreshold,
                isLowStock,
                movements);
        }
    }
}
