using System.Security.Cryptography;

namespace SaleInZim.Application.Common.Security;

/// <summary>
/// Generates opaque tokens (refresh, reset, activation) and the SHA-256 hashes under which
/// they are stored. Shared by the Auth/Users slices (&gt;3 consumers — promotion justified).
/// </summary>
public static class OpaqueToken
{
    /// <returns>The raw token (give to the client/email) and its hash (persist this).</returns>
    public static (string Token, string Hash) Generate()
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return (token, Hash(token));
    }

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
}
