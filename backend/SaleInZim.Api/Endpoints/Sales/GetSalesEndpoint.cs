using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Sales;
using SaleInZim.Domain.Sales;

namespace SaleInZim.Api.Endpoints.Sales;

public sealed class GetSalesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/sales")
            .WithTags("Sales")
            .MapGet("/", async Task<Ok<List<GetSales.Response>>> (
                DateTime? from, DateTime? to, int? customerId, SaleStatus? status,
                GetSales.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(from, to, customerId, status, ct)))
            .RequireAuthorization(AuthorizationPolicies.Sales)
            .WithName("GetSales");
    }
}
