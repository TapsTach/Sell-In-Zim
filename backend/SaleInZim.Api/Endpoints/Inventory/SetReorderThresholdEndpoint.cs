using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Inventory;

namespace SaleInZim.Api.Endpoints.Inventory;

public sealed class SetReorderThresholdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Inventory")
            .MapPut("/{id:int}/reorder-threshold",
                async Task<Results<Ok<SetReorderThreshold.Response>, BadRequest<string>>> (
                    int id, SetReorderThreshold.Request request, SetReorderThreshold.Handler handler,
                    CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(request with { ProductId = id }, ct);
                return result.Response is null
                    ? TypedResults.BadRequest(result.Error!)
                    : TypedResults.Ok(result.Response);
            })
            .RequireAuthorization(AuthorizationPolicies.Inventory)
            .WithName("SetReorderThreshold");
    }
}
