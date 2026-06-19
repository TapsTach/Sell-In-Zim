namespace SaleInZim.Infrastructure.Security;

/// <summary>
/// Bound from the "Jwt" configuration section. The dev signing key lives in
/// appsettings.Development.json; production must supply Jwt:Key via environment/secret store.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "SaleInZim";
    public string Audience { get; set; } = "SaleInZim";
    public int AccessTokenMinutes { get; set; } = 15;
}
