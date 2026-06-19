namespace SaleInZim.Domain.Users;

public sealed class UserAccount
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string Username { get; set; }

    /// <summary>Null while the account is pending first-time activation.</summary>
    public string? PasswordHash { get; set; }

    public UserRole Role { get; set; }
    public UserAccountStatus Status { get; set; }

    public int FailedSignInCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
