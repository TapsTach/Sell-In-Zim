using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Customers;

namespace SaleInZim.Api.Endpoints.Customers;

public sealed class CreateCustomerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/customers")
            .WithTags("Customers")
            .MapPost("/", async Task<Created<CreateCustomer.Response>> (
                CreateCustomer.Request request, CreateCustomer.Handler handler, CancellationToken ct) =>
            {
                var response = await handler.HandleAsync(request, ct);
                return TypedResults.Created($"/customers/{response.Id}", response);
            })
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("CreateCustomer");
    }
}
