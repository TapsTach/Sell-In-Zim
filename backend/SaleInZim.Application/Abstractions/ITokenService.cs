namespace SaleInZim.Application.Abstractions;

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);

/// <summary>Issues signed, short-lived access tokens. Implemented in Infrastructure (JWT).</summary>
public interface ITokenService
{
    AccessToken CreateAccessToken(int userId, string email, string role);
}
