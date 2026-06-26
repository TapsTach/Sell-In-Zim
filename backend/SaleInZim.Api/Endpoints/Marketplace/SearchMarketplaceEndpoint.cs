using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Marketplace;

namespace SaleInZim.Api.Endpoints.Marketplace;

public sealed class SearchMarketplaceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/marketplace")
            .WithTags("Marketplace")
            .MapGet("/products", async Task<Ok<List<SearchMarketplace.Response>>> (
                string? search, SearchMarketplace.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(search, ct)))
            // Public discovery surface — explicitly bypass the deny-by-default fallback policy.
            .AllowAnonymous()
            .WithName("SearchMarketplace");
    }
}
