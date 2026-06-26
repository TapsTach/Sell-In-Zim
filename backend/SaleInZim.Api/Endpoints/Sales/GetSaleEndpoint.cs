using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Sales;

namespace SaleInZim.Api.Endpoints.Sales;

public sealed class GetSaleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/sales")
            .WithTags("Sales")
            .MapGet("/{id:int}", async Task<Results<Ok<GetSale.Response>, NotFound>> (
                int id, GetSale.Handler handler, CancellationToken ct) =>
            {
                var sale = await handler.HandleAsync(id, ct);
                return sale is null
                    ? TypedResults.NotFound()
                    : TypedResults.Ok(sale);
            })
            .RequireAuthorization(AuthorizationPolicies.Sales)
            .WithName("GetSale");
    }
}
