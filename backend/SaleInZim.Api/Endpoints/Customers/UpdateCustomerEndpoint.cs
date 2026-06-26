using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Customers;

namespace SaleInZim.Api.Endpoints.Customers;

public sealed class UpdateCustomerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/customers")
            .WithTags("Customers")
            .MapPut("/{id:int}", async Task<Results<Ok<UpdateCustomer.Response>, NotFound>> (
                int id, UpdateCustomer.Request request, UpdateCustomer.Handler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(id, request, ct);
                return result.NotFound
                    ? TypedResults.NotFound()
                    : TypedResults.Ok(result.Response!);
            })
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("UpdateCustomer");
    }
}
