using SaleInZim.Application.Abstractions;

namespace SaleInZim.Api.Common.Endpoints;

public static class EndpointExtensions
{
    /// <summary>Registers every Application slice handler (scoped) via assembly scan.</summary>
    public static IServiceCollection AddHandlers(this IServiceCollection services)
    {
        var handlerTypes = typeof(ISaleInZimDbContext).Assembly
            .GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false }
                        && t.Name.EndsWith("Handler", StringComparison.Ordinal)
                        && t.Namespace?.Contains(".Features.", StringComparison.Ordinal) == true);

        foreach (var type in handlerTypes)
        {
            services.AddScoped(type);
        }

        return services;
    }

    /// <summary>Maps every IEndpoint implementation in the Api assembly via assembly scan.</summary>
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        var endpointTypes = typeof(EndpointExtensions).Assembly
            .GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                        && typeof(IEndpoint).IsAssignableFrom(t));

        foreach (var type in endpointTypes)
        {
            var endpoint = (IEndpoint)Activator.CreateInstance(type)!;
            endpoint.MapEndpoint(app);
        }

        return app;
    }
}
