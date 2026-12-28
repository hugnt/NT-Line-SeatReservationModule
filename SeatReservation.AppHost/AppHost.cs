var builder = DistributedApplication.CreateBuilder(args);

var disableFrontend = string.Equals(
    builder.Configuration["DISABLE_FRONTEND"],
    "true",
    StringComparison.OrdinalIgnoreCase);

var cache = builder.AddRedis("redis-cache")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithRedisInsight();

var api = builder.AddDotnetProject("dotnet-apiservice", "../SeatReservation.API/SeatReservation.API.csproj")
    .WithReference(cache, connectionName: "cache")
    .WaitFor(cache);

if (!disableFrontend)
{
    builder.AddViteApp("react-frontend", "../SeatReservation.UI")
        .WithNpm()
        .WithExternalHttpEndpoints()
        .WithReference(api)
        .WaitFor(api);
}

builder.Build().Run();
