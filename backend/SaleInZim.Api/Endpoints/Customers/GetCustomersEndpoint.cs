using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Customers;

namespace SaleInZim.Api.Endpoints.Customers;

public sealed class GetCustomersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/customers")
            .WithTags("Customers")
            .MapGet("/", async Task<Ok<List<GetCustomers.Response>>> (
                string? search, GetCustomers.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(search, ct)))
            .RequireAuthorization(AuthorizationPolicies.Sales)
            .WithName("GetCustomers");
    }
}
