using SaleInZim.Domain.Customers;

namespace SaleInZim.Domain.Sales;

public sealed class Sale
{
    public int Id { get; set; }

    /// <summary>Human-readable sale number, e.g. "S-000001". Unique per business.</summary>
    public required string Number { get; set; }

    public DateTime SoldAtUtc { get; set; }

    /// <summary>The cashier (user) who recorded the sale.</summary>
    public int CashierUserId { get; set; }

    /// <summary>Optional FK to <see cref="Customer"/>; required for credit sales (Module 06).</summary>
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }

    public SaleStatus Status { get; set; }

    public List<SaleLineItem> Lines { get; set; } = [];
    public List<SalePayment> Payments { get; set; } = [];
}
