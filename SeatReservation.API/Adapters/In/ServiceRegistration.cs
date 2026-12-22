using Asp.Versioning;
using FluentValidation;
using SeatReservation.API.Adapters.In.Filters;
using System.Threading.RateLimiting;

namespace SeatReservation.API.Adapters.In;

public static class ServiceRegistration
{
    public static IServiceCollection AddInboundAdapters(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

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

        services.AddScoped<IdempotencyFilter>();
        services.AddValidatorsFromAssemblyContaining<Program>();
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
