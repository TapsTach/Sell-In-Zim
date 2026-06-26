using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Reports;

namespace SaleInZim.Api.Endpoints.Reports;

public sealed class GetTopSellingProductsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/reports")
            .WithTags("Reports")
            .MapGet("/top-selling", async Task<Ok<List<GetTopSellingProducts.Row>>> (
                [AsParameters] GetTopSellingProducts.Request request,
                GetTopSellingProducts.Handler handler,
                CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(request, ct)))
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("GetTopSellingProducts");
    }
}
