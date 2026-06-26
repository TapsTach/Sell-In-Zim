using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Inventory;

namespace SaleInZim.Api.Endpoints.Inventory;

public sealed class GetInventoryOverviewEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/inventory")
            .WithTags("Inventory")
            .MapGet("/", async Task<Ok<List<GetInventoryOverview.Response>>> (
                bool? lowStockOnly, GetInventoryOverview.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(lowStockOnly ?? false, ct)))
            .RequireAuthorization(AuthorizationPolicies.Inventory)
            .WithName("GetInventoryOverview");
    }
}
