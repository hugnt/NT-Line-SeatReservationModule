using SeatReservation.API.Adapters.In;
using SeatReservation.API.Adapters.In.Endpoints;
using SeatReservation.API.Adapters.Out;
using SeatReservation.API.Adapters.Out.Persistence;
using SeatReservation.API.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(opt =>
{
    opt.ValidateScopes = true;
    opt.ValidateOnBuild = true;
});

builder.AddServiceDefaults();
builder.AddRedisClient("cache");

builder.Services
    .AddCore()
    .AddOutboundAdapters(builder.Configuration)
    .AddInboundAdapters();

var app = builder.Build();

await app.InitializeDatabaseAsync();

app.MapDefaultEndpoints();
app.UseExceptionHandler();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(opt =>
    {
        foreach (var (_, segment, isDeprecated) in ApiVersions.All.Reverse())
        {
            var title = isDeprecated
                ? $"SeatReservation API {segment} (Deprecated)"
                : $"SeatReservation API {segment}";
            opt.SwaggerEndpoint($"/openapi/{segment}.json", title);
        }

        opt.RoutePrefix = "swagger";
    });
}

app.MapEndpoints();
app.Run();