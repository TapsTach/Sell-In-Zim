using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Inventory;

namespace SaleInZim.Api.Endpoints.Inventory;

public sealed class GetLowStockProductsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/inventory")
            .WithTags("Inventory")
            .MapGet("/low-stock", async Task<Ok<List<GetLowStockProducts.Response>>> (
                GetLowStockProducts.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(ct)))
            .RequireAuthorization(AuthorizationPolicies.Inventory)
            .WithName("GetLowStockProducts");
    }
}
