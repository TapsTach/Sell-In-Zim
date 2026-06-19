using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Products;

namespace SaleInZim.Api.Endpoints.Products;

public sealed class CreateProductEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Products")
            .MapPost("/", async Task<Results<Created<CreateProduct.Response>, BadRequest<string>>> (
                CreateProduct.Request request, CreateProduct.Handler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(request, ct);
                return result.Response is null
                    ? TypedResults.BadRequest(result.Error!)
                    : TypedResults.Created($"/products/{result.Response.Id}", result.Response);
            })
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("CreateProduct");
    }
}
