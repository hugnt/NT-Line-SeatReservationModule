using Asp.Versioning;

namespace SeatReservation.API.Adapters.In;

public static class ServiceRegistration
{
    public static IServiceCollection AddInboundAdapters(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddProblemDetails();

        // API Versioning (v1 & v2)
        services.AddApiVersioning(opt =>
        {
            opt.DefaultApiVersion = new ApiVersion(2, 0);
            opt.AssumeDefaultVersionWhenUnspecified = true;
            opt.ReportApiVersions = true;
            opt.ApiVersionReader = new UrlSegmentApiVersionReader();
            opt.Policies.Sunset(1.0).Effective(DateTimeOffset.Parse("2027-06-01"));
        })
        .AddMvc()
        .AddApiExplorer(opt =>
        {
            opt.GroupNameFormat = "'v'VVV";
            opt.SubstituteApiVersionInUrl = true;
        });

        services.AddOpenApi("v1");
        services.AddOpenApi("v2");

        // Khi làm luồng Reservation thì bật thêm:
        // services.AddScoped<IdempotencyFilter>();
        // services.AddValidatorsFromAssemblyContaining<Program>();
        // services.AddRateLimiter(...);

        return services;
    }
}
