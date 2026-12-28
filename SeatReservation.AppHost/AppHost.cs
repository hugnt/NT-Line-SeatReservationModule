var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("redis-cache")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithRedisInsight();

var api = builder.AddDotnetProject("dotnet-apiservice", "../SeatReservation.API/SeatReservation.API.csproj")
    .WithReference(cache)
    .WaitFor(cache);

builder.AddViteApp("react-frontend", "../SeatReservation.UI")
    .WithNpm()
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
