using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Sales;

namespace SaleInZim.Api.Endpoints.Sales;

public sealed class ReturnSaleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/sales")
            .WithTags("Sales")
            .MapPost("/{id:int}/return",
                async Task<Results<Ok<ReturnSale.Response>, NotFound, BadRequest<string>>> (
                    int id, ReturnSale.Handler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(id, ct);
                if (result.NotFound)
                {
                    return TypedResults.NotFound();
                }

                return result.Response is null
                    ? TypedResults.BadRequest(result.Error!)
                    : TypedResults.Ok(result.Response);
            })
            .RequireAuthorization(AuthorizationPolicies.Sales)
            .WithName("ReturnSale");
    }
}
