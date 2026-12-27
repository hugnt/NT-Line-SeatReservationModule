var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithRedisInsight();

var api = builder.AddDotnetProject("apiservice", "../SeatReservation.API/SeatReservation.API.csproj")
    .WithReference(cache)
    .WaitFor(cache);

builder.AddViteApp("frontend", "../SeatReservation.UI")
    .WithNpm()
    .WithExternalHttpEndpoints()
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
