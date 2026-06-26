using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SaleInZim.Application.Abstractions;
using SaleInZim.Domain.Auditing;
using SaleInZim.Domain.Inventory;
using SaleInZim.Domain.Products;
using SaleInZim.Domain.Sales;

namespace SaleInZim.Application.Features.Sales;

public static class CreateSale
{
    /// <summary>Tolerance for matching payments to the sale total (rounding/cash handling).</summary>
    private const decimal PaymentTolerance = 0.01m;

    public sealed record LineRequest
    {
        public int ProductId { get; init; }

        [Range(1, int.MaxValue)]
        public int Quantity { get; init; }

        /// <summary>Optional override; falls back to the product's catalog price when null.</summary>
        [Range(0, double.MaxValue)]
        public decimal? UnitPrice { get; init; }

        /// <summary>Optional per-line discount applied to this line's gross amount.</summary>
        [Range(0, double.MaxValue)]
        public decimal LineDiscount { get; init; }
    }

    public sealed record PaymentRequest
    {
        [Required, EnumDataType(typeof(PaymentMethod))]
        public PaymentMethod Method { get; init; }

        [Range(0, double.MaxValue)]
        public decimal Amount { get; init; }
    }

    public sealed record Request
    {
        public int? CustomerId { get; init; }

        [MinLength(1)]
        public required List<LineRequest> Lines { get; init; }

        /// <summary>Sale-level discount applied after line totals are summed.</summary>
        [Range(0, double.MaxValue)]
        public decimal Discount { get; init; }

        /// <summary>Tax amount added to the discounted subtotal.</summary>
        [Range(0, double.MaxValue)]
        public decimal Tax { get; init; }

        [MinLength(1)]
        public required List<PaymentRequest> Payments { get; init; }
    }

    public sealed record LineResponse(
        int Id,
        int ProductId,
        string ProductName,
        int Quantity,
        decimal UnitPrice,
        decimal LineTotal);

    public sealed record PaymentResponse(string Method, decimal Amount);

    public sealed record Response(
        int Id,
        string Number,
        DateTime SoldAtUtc,
        int? CustomerId,
        string? CustomerName,
        decimal Subtotal,
        decimal Discount,
        decimal Tax,
        decimal Total,
        string Status,
        List<LineResponse> Lines,
        List<PaymentResponse> Payments);

    public sealed record Result(Response? Response, string? Error);

    public sealed class Handler(
        ISaleInZimDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        public async Task<Result> HandleAsync(Request request, CancellationToken ct)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            // Resolve every requested product up-front; reject if any is missing or inactive.
            var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
            var products = await db.Products
                .Where(p => productIds.Contains(p.Id))
                .Select(p => new { p.Id, p.Name, p.Price, p.Status })
                .ToListAsync(ct);

            foreach (var productId in productIds)
            {
                var product = products.FirstOrDefault(p => p.Id == productId);
                if (product is null)
                {
                    return new Result(null, $"Product {productId} does not exist.");
                }

                if (product.Status != ProductStatus.Active)
                {
                    return new Result(null, $"Product '{product.Name}' is not active and cannot be sold.");
                }
            }

            // Validate stock for every line BEFORE committing. The sale and its stock movements are
            // written in one SaveChanges transaction, so a sale never partially deducts stock.
            // NOTE: this is a read-then-write check — two concurrent sales of the last unit can both
            // pass validation and oversell. Not guarded against in the single-cashier MVP (Phase-2 concern).
            var onHandByProduct = await db.StockMovements
                .Where(m => productIds.Contains(m.ProductId))
                .GroupBy(m => m.ProductId)
                .Select(g => new { ProductId = g.Key, OnHand = g.Sum(m => m.Quantity) })
                .ToDictionaryAsync(x => x.ProductId, x => x.OnHand, ct);

            var requestedByProduct = request.Lines
                .GroupBy(l => l.ProductId)
                .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

            foreach (var (productId, requestedQty) in requestedByProduct)
            {
                var onHand = onHandByProduct.GetValueOrDefault(productId);
                if (onHand < requestedQty)
                {
                    var name = products.First(p => p.Id == productId).Name;
                    return new Result(null,
                        $"Insufficient stock for '{name}': {onHand} on hand, {requestedQty} requested.");
                }
            }

            // Compute totals.
            var lines = new List<SaleLineItem>(request.Lines.Count);
            decimal subtotal = 0m;
            foreach (var lineRequest in request.Lines)
            {
                var product = products.First(p => p.Id == lineRequest.ProductId);
                var unitPrice = lineRequest.UnitPrice ?? product.Price;
                var lineTotal = (unitPrice * lineRequest.Quantity) - lineRequest.LineDiscount;
                if (lineTotal < 0m)
                {
                    return new Result(null, $"The discount on '{product.Name}' exceeds the line amount.");
                }

                lines.Add(new SaleLineItem
                {
                    ProductId = lineRequest.ProductId,
                    Quantity = lineRequest.Quantity,
                    UnitPrice = unitPrice,
                    LineTotal = lineTotal,
                });
                subtotal += lineTotal;
            }

            var total = subtotal - request.Discount + request.Tax;
            if (total < 0m)
            {
                return new Result(null, "The sale discount exceeds the sale amount.");
            }

            // Payments must cover the total (within tolerance) and never over/under-pay.
            var paymentsTotal = request.Payments.Sum(p => p.Amount);
            if (Math.Abs(paymentsTotal - total) > PaymentTolerance)
            {
                return new Result(null,
                    $"Payments ({paymentsTotal:0.00}) do not match the sale total ({total:0.00}).");
            }

            // Credit sales require a credit-flagged customer.
            if (request.Payments.Any(p => p.Method == PaymentMethod.Credit))
            {
                if (request.CustomerId is not int customerId)
                {
                    return new Result(null, "A credit payment requires a customer.");
                }

                var isCreditCustomer = await db.Customers
                    .Where(c => c.Id == customerId)
                    .Select(c => (bool?)c.IsCreditCustomer)
                    .FirstOrDefaultAsync(ct);
                if (isCreditCustomer is null)
                {
                    return new Result(null, "The selected customer does not exist.");
                }

                if (isCreditCustomer != true)
                {
                    return new Result(null, "The selected customer is not enabled for credit sales.");
                }
            }
            else if (request.CustomerId is int customerId
                && !await db.Customers.AnyAsync(c => c.Id == customerId, ct))
            {
                return new Result(null, "The selected customer does not exist.");
            }

            var sale = new Sale
            {
                Number = await GenerateNumberAsync(ct),
                SoldAtUtc = now,
                CashierUserId = currentUser.UserId,
                CustomerId = request.CustomerId,
                Subtotal = subtotal,
                Discount = request.Discount,
                Tax = request.Tax,
                Total = total,
                Status = SaleStatus.Completed,
                Lines = lines,
                Payments = request.Payments
                    .Select(p => new SalePayment { Method = p.Method, Amount = p.Amount })
                    .ToList(),
            };
            db.Sales.Add(sale);

            // Issue stock for each line (negative quantity) in the SAME transaction as the sale.
            foreach (var line in lines)
            {
                db.StockMovements.Add(new StockMovement
                {
                    ProductId = line.ProductId,
                    Type = StockMovementType.Issue,
                    Quantity = -line.Quantity,
                    Reason = $"Sale {sale.Number}",
                    OccurredAtUtc = now,
                    RecordedByUserId = currentUser.UserId,
                });
            }

            db.AuditLog.Add(new AuditLogEntry
            {
                EventType = AuditEventType.SaleCompleted,
                UserAccountId = currentUser.UserId,
                Details = $"Completed sale {sale.Number} for {sale.Total:0.00} ({lines.Count} line(s)).",
                OccurredAtUtc = now,
            });

            await db.SaveChangesAsync(ct);

            var customerName = sale.CustomerId is null
                ? null
                : await db.Customers
                    .Where(c => c.Id == sale.CustomerId)
                    .Select(c => c.FullName)
                    .FirstOrDefaultAsync(ct);

            return new Result(new Response(
                sale.Id,
                sale.Number,
                sale.SoldAtUtc,
                sale.CustomerId,
                customerName,
                sale.Subtotal,
                sale.Discount,
                sale.Tax,
                sale.Total,
                sale.Status.ToString(),
                lines.Select(l => new LineResponse(
                    l.Id,
                    l.ProductId,
                    products.First(p => p.Id == l.ProductId).Name,
                    l.Quantity,
                    l.UnitPrice,
                    l.LineTotal)).ToList(),
                sale.Payments.Select(p => new PaymentResponse(p.Method.ToString(), p.Amount)).ToList()),
                null);
        }

        /// <summary>
        /// Generates the next sequential sale number ("S-000001"). Derived from the highest existing
        /// sale id so it stays gap-tolerant; the unique index on Number guards against collisions.
        /// </summary>
        private async Task<string> GenerateNumberAsync(CancellationToken ct)
        {
            var lastId = await db.Sales
                .OrderByDescending(s => s.Id)
                .Select(s => (int?)s.Id)
                .FirstOrDefaultAsync(ct) ?? 0;
            return $"S-{lastId + 1:000000}";
        }
    }
}
