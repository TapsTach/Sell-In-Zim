namespace SaleInZim.Domain.Customers;

public sealed class Customer
{
    public int Id { get; set; }

    public required string FullName { get; set; }

    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Notes { get; set; }

    /// <summary>Whether this customer may buy on a credit account at the POS (Module 05).</summary>
    public bool IsCreditCustomer { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
