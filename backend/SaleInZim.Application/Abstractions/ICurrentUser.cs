namespace SaleInZim.Application.Abstractions;

/// <summary>
/// The authenticated caller. Implemented in Api from HttpContext claims; handlers that need
/// the caller's identity depend on this, never on ASP.NET types.
/// </summary>
public interface ICurrentUser
{
    int UserId { get; }
    string Role { get; }
}
