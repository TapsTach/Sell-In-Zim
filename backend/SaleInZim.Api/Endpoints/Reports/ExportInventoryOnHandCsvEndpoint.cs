using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Reports;

namespace SaleInZim.Api.Endpoints.Reports;

public sealed class ExportInventoryOnHandCsvEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/reports")
            .WithTags("Reports")
            .MapGet("/inventory-on-hand/export.csv", async Task<FileContentHttpResult> (
                ExportInventoryOnHandCsv.Handler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(ct);
                return TypedResults.File(result.Content, "text/csv", result.FileName);
            })
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("ExportInventoryOnHandCsv");
    }
}
