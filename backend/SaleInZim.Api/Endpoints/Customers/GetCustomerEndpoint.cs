using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Customers;

namespace SaleInZim.Api.Endpoints.Customers;

public sealed class GetCustomerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/customers")
            .WithTags("Customers")
            .MapGet("/{id:int}", async Task<Results<Ok<GetCustomer.Response>, NotFound>> (
                int id, GetCustomer.Handler handler, CancellationToken ct) =>
            {
                var customer = await handler.HandleAsync(id, ct);
                return customer is null
                    ? TypedResults.NotFound()
                    : TypedResults.Ok(customer);
            })
            .RequireAuthorization(AuthorizationPolicies.Sales)
            .WithName("GetCustomer");
    }
}
