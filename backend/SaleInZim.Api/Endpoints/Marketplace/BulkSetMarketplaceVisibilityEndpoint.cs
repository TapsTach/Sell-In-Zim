using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Marketplace;

namespace SaleInZim.Api.Endpoints.Marketplace;

public sealed class BulkSetMarketplaceVisibilityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Marketplace")
            .MapPut("/marketplace-visibility/bulk",
                async Task<Ok<BulkSetMarketplaceVisibility.Response>> (
                    BulkSetMarketplaceVisibility.Request request,
                    BulkSetMarketplaceVisibility.Handler handler, CancellationToken ct) =>
                    TypedResults.Ok(await handler.HandleAsync(request, ct)))
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("BulkSetMarketplaceVisibility");
    }
}
