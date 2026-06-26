using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Inventory;

namespace SaleInZim.Api.Endpoints.Inventory;

public sealed class GetProductStockEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Inventory")
            .MapGet("/{id:int}/stock", async Task<Results<Ok<GetProductStock.Response>, NotFound>> (
                int id, GetProductStock.Handler handler, CancellationToken ct) =>
            {
                var response = await handler.HandleAsync(id, ct);
                return response is null
                    ? TypedResults.NotFound()
                    : TypedResults.Ok(response);
            })
            .RequireAuthorization(AuthorizationPolicies.Inventory)
            .WithName("GetProductStock");
    }
}
