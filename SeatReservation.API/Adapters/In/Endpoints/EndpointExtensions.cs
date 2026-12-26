using System.Reflection;

namespace SeatReservation.API.Adapters.In.Endpoints;

public static class EndpointExtensions
{
    public static IEndpointRouteBuilder MapEndpoints(this WebApplication app, Assembly? assembly = null)
    {
        var apiVersionSet = ApiVersions.BuildVersionSet(app);

        var versionedGroup = app
            .MapGroup("api/v{version:apiVersion}")
            .WithApiVersionSet(apiVersionSet);

        var targetAssembly = assembly ?? typeof(IEndpoint).Assembly;

        var endpointTypes = targetAssembly
            .GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                        && t.IsAssignableTo(typeof(IEndpoint)));

        foreach (var type in endpointTypes)
        {
            var endpoint = (IEndpoint)Activator.CreateInstance(type)!;
            endpoint.Map(versionedGroup);
        }

        return app;
    }
}
