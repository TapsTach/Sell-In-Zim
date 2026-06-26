using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Reports;

namespace SaleInZim.Api.Endpoints.Reports;

public sealed class GetLowStockReportEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/reports")
            .WithTags("Reports")
            .MapGet("/low-stock", async Task<Ok<List<GetLowStockReport.Row>>> (
                GetLowStockReport.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(ct)))
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("GetLowStockReport");
    }
}
