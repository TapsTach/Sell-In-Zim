using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Products;

namespace SaleInZim.Api.Endpoints.Products;

public sealed class SetProductMarketplaceVisibilityEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Products")
            .MapPut("/{id:int}/marketplace-visibility",
                async Task<Results<Ok<SetProductMarketplaceVisibility.Response>, NotFound>> (
                    int id, SetProductMarketplaceVisibility.Request request,
                    SetProductMarketplaceVisibility.Handler handler, CancellationToken ct) =>
                {
                    var result = await handler.HandleAsync(id, request, ct);
                    return result.NotFound
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(result.Response!);
                })
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("SetProductMarketplaceVisibility");
    }
}
