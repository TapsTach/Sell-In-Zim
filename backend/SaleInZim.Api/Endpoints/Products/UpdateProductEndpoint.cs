using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Products;

namespace SaleInZim.Api.Endpoints.Products;

public sealed class UpdateProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Products")
            .MapPut("/{id:int}", async Task<Results<Ok<UpdateProduct.Response>, NotFound, BadRequest<string>>> (
                int id, UpdateProduct.Request request, UpdateProduct.Handler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(id, request, ct);
                if (result.NotFound)
                {
                    return TypedResults.NotFound();
                }

                return result.Response is null
                    ? TypedResults.BadRequest(result.Error!)
                    : TypedResults.Ok(result.Response);
            })
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("UpdateProduct");
    }
}
