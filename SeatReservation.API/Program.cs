using SeatReservation.API.Adapters.In;
using SeatReservation.API.Adapters.Out;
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
    .AddOutboundAdapters()
    .AddInboundAdapters();

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseExceptionHandler();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(opt =>
    {
        opt.SwaggerEndpoint("/openapi/v2.json", "SeatReservation API v2");
        opt.SwaggerEndpoint("/openapi/v1.json", "SeatReservation API v1 (Deprecated)");
        opt.RoutePrefix = "swagger";
    });
}

app.MapControllers();
app.Run();