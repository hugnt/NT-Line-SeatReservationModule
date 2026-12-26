using Asp.Versioning;
using SeatReservation.API.Adapters.In.Endpoints;
using SeatReservation.API.Adapters.In.Filters;
using System.Threading.RateLimiting;

namespace SeatReservation.API.Adapters.In;

public static class ServiceRegistration
{
    public static IServiceCollection AddInboundAdapters(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        // API Versioning (v1 & v2)
        services.AddApiVersioning(opt =>
        {
            opt.DefaultApiVersion = ApiVersions.Default;
            opt.AssumeDefaultVersionWhenUnspecified = true;
            opt.ReportApiVersions = true;
            opt.ApiVersionReader = new UrlSegmentApiVersionReader();
            opt.Policies.Sunset(ApiVersions.V1).Effective(DateTimeOffset.Parse("2027-06-01"));
        })
        .AddApiExplorer(opt =>
        {
            opt.GroupNameFormat = "'v'VVV";
            opt.SubstituteApiVersionInUrl = true;
        });

        foreach (var (_, segment, _) in ApiVersions.All)
        {
            services.AddOpenApi(segment);
        }

        services.AddRateLimiter(opt =>
        {
            opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opt.AddPolicy("hold-seats", context =>
            {
                var partitionKey = context.Request.Headers["X-Guest-Id"].FirstOrDefault()
                    ?? context.Connection.RemoteIpAddress?.ToString()
                    ?? "anonymous";

                return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });
        });

        return services;
    }
}
