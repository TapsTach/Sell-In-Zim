using SaleInZim.Application.Abstractions;

namespace SaleInZim.Api.Common.Auth;

/// <summary>Implements the Application's ICurrentUser port from the JWT claims on HttpContext.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public int UserId =>
        int.TryParse(
            httpContextAccessor.HttpContext?.User.FindFirst("sub")?.Value, out var id)
            ? id
            : throw new InvalidOperationException("No authenticated user on the current request.");

    public string Role =>
        httpContextAccessor.HttpContext?.User.FindFirst("role")?.Value
        ?? throw new InvalidOperationException("No authenticated user on the current request.");
}
