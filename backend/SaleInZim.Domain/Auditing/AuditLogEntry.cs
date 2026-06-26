namespace SaleInZim.Domain.Auditing;

public enum AuditEventType
{
    SignIn = 1,
    SignInFailed = 2,
    SignOut = 3,

    ProductCreated = 10,
    ProductUpdated = 11,
    ProductMarketplaceVisibilityChanged = 12,

    BusinessCreated = 20,
    BusinessUpdated = 21,

    StockMovementRecorded = 30,
    ReorderThresholdChanged = 31,

    CustomerCreated = 40,
    CustomerUpdated = 41,

    SaleCompleted = 50,
    SaleReturned = 51,

    MarketplaceListingChanged = 60,
    MarketplaceVisibilityBulkChanged = 61,
}

public sealed class AuditLogEntry
{
    public long Id { get; set; }
    public AuditEventType EventType { get; set; }

    /// <summary>Null when the attempt could not be tied to an account (unknown email).</summary>
    public int? UserAccountId { get; set; }

    /// <summary>Email as submitted, kept even for unknown accounts.</summary>
    public string? Email { get; set; }

    public string? IpAddress { get; set; }

    /// <summary>Free-form context, e.g. which fields changed in an update.</summary>
    public string? Details { get; set; }

    public DateTime OccurredAtUtc { get; set; }
}
