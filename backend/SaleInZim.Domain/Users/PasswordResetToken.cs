namespace SaleInZim.Domain.Users;

/// <summary>Single-use, time-limited password reset token (hash stored, raw value emailed).</summary>
public sealed class PasswordResetToken
{
    public int Id { get; set; }
    public int UserAccountId { get; set; }
    public UserAccount? UserAccount { get; set; }

    public required string TokenHash { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }
}
