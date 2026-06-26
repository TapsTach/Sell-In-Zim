using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Reports;

namespace SaleInZim.Api.Endpoints.Reports;

public sealed class ExportSalesReportCsvEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/reports")
            .WithTags("Reports")
            .MapGet("/sales/export.csv", async Task<FileContentHttpResult> (
                [AsParameters] GetSalesReport.Request request,
                ExportSalesReportCsv.Handler handler,
                CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(request, ct);
                return TypedResults.File(result.Content, "text/csv", result.FileName);
            })
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("ExportSalesReportCsv");
    }
}
