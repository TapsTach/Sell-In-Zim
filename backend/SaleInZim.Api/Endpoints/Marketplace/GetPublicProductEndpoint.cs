using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Marketplace;

namespace SaleInZim.Api.Endpoints.Marketplace;

public sealed class GetPublicProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/marketplace")
            .WithTags("Marketplace")
            .MapGet("/products/{productId:int}",
                async Task<Results<Ok<GetPublicProduct.Response>, NotFound>> (
                    int productId, GetPublicProduct.Handler handler, CancellationToken ct) =>
                {
                    var product = await handler.HandleAsync(productId, ct);
                    return product is null ? TypedResults.NotFound() : TypedResults.Ok(product);
                })
            // Public discovery surface — explicitly bypass the deny-by-default fallback policy.
            .AllowAnonymous()
            .WithName("GetPublicProduct");
    }
}
