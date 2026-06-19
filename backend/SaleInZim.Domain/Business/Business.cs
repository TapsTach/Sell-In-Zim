namespace SaleInZim.Domain.Business;

/// <summary>
/// The tenant/shop root (Module 01). Keep it simple — no branches yet.
/// </summary>
public sealed class Business
{
    public int Id { get; set; }

    public required string Name { get; set; }
    public required string Category { get; set; }

    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? PhysicalAddress { get; set; }
    public string? City { get; set; }

    public string? LogoBlobReference { get; set; }

    /// <summary>Whether the business is listed on the public marketplace (Module 07).</summary>
    public bool IsMarketplaceVisible { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
