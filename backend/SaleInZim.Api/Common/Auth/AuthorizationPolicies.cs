using Microsoft.AspNetCore.Authorization;

namespace SaleInZim.Api.Common.Auth;

/// <summary>
/// The single place where authorization policies are defined. Endpoints must opt into one of
/// these explicitly; anything without auth metadata falls back to deny-by-default
/// (authenticated user required) via the fallback policy.
/// </summary>
public static class AuthorizationPolicies
{
    public const string Owner = "Owner";
    public const string Administrator = "Administrator";
    public const string Manager = "Manager";
    public const string Cashier = "Cashier";
    public const string StockClerk = "StockClerk";

    /// <summary>Owner, Administrator or Manager — the business management tier.</summary>
    public const string Management = "Management";

    /// <summary>Anyone who can run the POS: Owner, Administrator, Manager or Cashier.</summary>
    public const string Sales = "Sales";

    /// <summary>Owner, Administrator, Manager or StockClerk — anyone who manages stock.</summary>
    public const string Inventory = "Inventory";

    /// <summary>Any signed-in user, regardless of role.</summary>
    public const string Authenticated = "Authenticated";

    public static IServiceCollection AddAppAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(Owner, p => p.RequireRole(Owner))
            .AddPolicy(Administrator, p => p.RequireRole(Administrator))
            .AddPolicy(Manager, p => p.RequireRole(Manager))
            .AddPolicy(Cashier, p => p.RequireRole(Cashier))
            .AddPolicy(StockClerk, p => p.RequireRole(StockClerk))
            .AddPolicy(Management, p => p.RequireRole(Owner, Administrator, Manager))
            .AddPolicy(Sales, p => p.RequireRole(Owner, Administrator, Manager, Cashier))
            .AddPolicy(Inventory, p => p.RequireRole(Owner, Administrator, Manager, StockClerk))
            .AddPolicy(Authenticated, p => p.RequireAuthenticatedUser())
            // Deny by default: endpoints without explicit auth metadata require authentication.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }
}
