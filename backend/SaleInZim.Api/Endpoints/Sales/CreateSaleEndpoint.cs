using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Sales;

namespace SaleInZim.Api.Endpoints.Sales;

public sealed class CreateSaleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/sales")
            .WithTags("Sales")
            .MapPost("/", async Task<Results<Created<CreateSale.Response>, BadRequest<string>>> (
                CreateSale.Request request, CreateSale.Handler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(request, ct);
                return result.Response is null
                    ? TypedResults.BadRequest(result.Error!)
                    : TypedResults.Created($"/sales/{result.Response.Id}", result.Response);
            })
            .RequireAuthorization(AuthorizationPolicies.Sales)
            .WithName("CreateSale");
    }
}
