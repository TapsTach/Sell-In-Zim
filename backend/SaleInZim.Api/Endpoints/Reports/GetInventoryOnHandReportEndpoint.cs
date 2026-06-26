using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Reports;

namespace SaleInZim.Api.Endpoints.Reports;

public sealed class GetInventoryOnHandReportEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/reports")
            .WithTags("Reports")
            .MapGet("/inventory-on-hand", async Task<Ok<GetInventoryOnHandReport.Response>> (
                GetInventoryOnHandReport.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(ct)))
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("GetInventoryOnHandReport");
    }
}
