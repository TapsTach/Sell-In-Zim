using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Marketplace;

namespace SaleInZim.Api.Endpoints.Marketplace;

public sealed class GetPublicShopEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/marketplace")
            .WithTags("Marketplace")
            .MapGet("/shops/{businessId:int}",
                async Task<Results<Ok<GetPublicShop.Response>, NotFound>> (
                    int businessId, GetPublicShop.Handler handler, CancellationToken ct) =>
                {
                    var shop = await handler.HandleAsync(businessId, ct);
                    return shop is null ? TypedResults.NotFound() : TypedResults.Ok(shop);
                })
            // Public discovery surface — explicitly bypass the deny-by-default fallback policy.
            .AllowAnonymous()
            .WithName("GetPublicShop");
    }
}
