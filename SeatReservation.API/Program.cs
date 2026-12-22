using SeatReservation.API.Adapters.In;
using SeatReservation.API.Adapters.Out;
using SeatReservation.API.Core;

var builder = WebApplication.CreateBuilder(args);

// Bắt lỗi sai DI Lifetime (Captive Dependency) ngay lúc khởi động
builder.Host.UseDefaultServiceProvider(opt =>
{
    opt.ValidateScopes = true;
    opt.ValidateOnBuild = true;
});

builder.AddServiceDefaults();

// Thứ tự quan trọng: AddCore() trước -> AddOutboundAdapters() sau để Scrutor Decorate hoạt động
builder.Services
    .AddCore()
    .AddOutboundAdapters(builder.Configuration)
    .AddInboundAdapters();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
