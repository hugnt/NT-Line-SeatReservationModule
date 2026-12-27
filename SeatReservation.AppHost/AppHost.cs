var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithRedisInsight();

var api = builder.AddDotnetProject("seat-reservation", "../SeatReservation.API/SeatReservation.API.csproj")
    .WithReference(cache)
    .WaitFor(cache);

builder.Build().Run();
