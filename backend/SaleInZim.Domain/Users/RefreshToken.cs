namespace SaleInZim.Domain.Users;

/// <summary>
/// Opaque, rotating session credential. Only the SHA-256 hash of the token value is stored.
/// </summary>
public sealed class RefreshToken
{
    public int Id { get; set; }
    public int UserAccountId { get; set; }
    public UserAccount? UserAccount { get; set; }

    public required string TokenHash { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }

    /// <summary>Hash of the token that replaced this one when it was rotated.</summary>
    public string? ReplacedByTokenHash { get; set; }
}
