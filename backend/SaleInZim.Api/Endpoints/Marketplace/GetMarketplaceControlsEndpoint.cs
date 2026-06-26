using Microsoft.AspNetCore.Http.HttpResults;
using SaleInZim.Api.Common.Auth;
using SaleInZim.Api.Common.Endpoints;
using SaleInZim.Application.Features.Marketplace;
using SaleInZim.Domain.Products;

namespace SaleInZim.Api.Endpoints.Marketplace;

public sealed class GetMarketplaceControlsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGroup("/products")
            .WithTags("Marketplace")
            .MapGet("/marketplace-controls", async Task<Ok<List<GetMarketplaceControls.Response>>> (
                string? search, ProductStatus? status,
                GetMarketplaceControls.Handler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.HandleAsync(search, status, ct)))
            .RequireAuthorization(AuthorizationPolicies.Management)
            .WithName("GetMarketplaceControls");
    }
}
