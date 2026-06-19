namespace SaleInZim.Api.Common.Endpoints;

/// <summary>
/// Implemented by the nested Endpoint class of every vertical slice.
/// Discovered and mapped automatically by <see cref="EndpointExtensions.MapEndpoints"/> —
/// never register endpoints manually in Program.cs.
/// </summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
