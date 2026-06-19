using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Products;

namespace SaleInZim.Api.Endpoints.Products;

public sealed class GetProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Products")
            .MapGet("/{id:int}", async Task<Results<Ok<GetProduct.Response>, NotFound>> (
                int id, GetProduct.Handler handler, CancellationToken ct) =>
            {
                var product = await handler.HandleAsync(id, ct);
                return product is null
                    ? TypedResults.NotFound()
                    : TypedResults.Ok(product);
            })
            .RequireAuthorization(AuthorizationPolicies.Sales)
            .WithName("GetProduct");
    }
}
