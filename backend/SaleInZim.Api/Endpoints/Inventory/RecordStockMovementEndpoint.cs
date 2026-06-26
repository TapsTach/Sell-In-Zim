using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Inventory;

namespace SaleInZim.Api.Endpoints.Inventory;

public sealed class RecordStockMovementEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Inventory")
            .MapPost("/{id:int}/stock/movements",
                async Task<Results<Created<RecordStockMovement.Response>, BadRequest<string>>> (
                    int id, RecordStockMovement.Request request, RecordStockMovement.Handler handler,
                    CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(request with { ProductId = id }, ct);
                return result.Response is null
                    ? TypedResults.BadRequest(result.Error!)
                    : TypedResults.Created($"/products/{id}/stock", result.Response);
            })
            .RequireAuthorization(AuthorizationPolicies.Inventory)
            .WithName("RecordStockMovement");
    }
}
