namespace SaleInZim.Domain.Users;

/// <summary>Single-use, time-limited first-time-setup token for pending accounts.</summary>
public sealed class ActivationToken
{
    public int Id { get; set; }
    public int UserAccountId { get; set; }
    public UserAccount? UserAccount { get; set; }

    public required string TokenHash { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }
}
