using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Marketplace;

namespace SaleInZim.Api.Endpoints.Marketplace;

public sealed class SetMarketplaceListingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Marketplace")
            .MapPut("/{id:int}/marketplace-listing",
                async Task<Results<Ok<SetMarketplaceListing.Response>, NotFound>> (
                    int id, SetMarketplaceListing.Request request,
                    SetMarketplaceListing.Handler handler, CancellationToken ct) =>
                {
                    var result = await handler.HandleAsync(id, request, ct);
                    return result.NotFound
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(result.Response!);
                })
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("SetMarketplaceListing");
    }
}
