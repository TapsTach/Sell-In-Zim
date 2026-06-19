using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Products;
using SaleInZim.Domain.Products;

namespace SaleInZim.Api.Endpoints.Products;

public sealed class GetProductsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Products")
            .MapGet("/", async Task<Ok<List<GetProducts.Response>>> (
                string? search, ProductStatus? status, GetProducts.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(search, status, ct)))
            .RequireAuthorization(AuthorizationPolicies.Sales)
            .WithName("GetProducts");
    }
}
