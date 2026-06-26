using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Reports;

namespace SaleInZim.Api.Endpoints.Reports;

public sealed class GetSalesByPaymentMethodEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/reports")
            .WithTags("Reports")
            .MapGet("/sales-by-payment-method", async Task<Ok<GetSalesByPaymentMethod.Response>> (
                [AsParameters] GetSalesByPaymentMethod.Request request,
                GetSalesByPaymentMethod.Handler handler,
                CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(request, ct)))
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("GetSalesByPaymentMethod");
    }
}
