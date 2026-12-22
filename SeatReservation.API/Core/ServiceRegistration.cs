using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Services;

namespace SeatReservation.API.Core;

public static class ServiceRegistration
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddScoped<ISeatService, SeatService>();
        services.AddScoped<IReservationService, ReservationService>();

        return services;
    }
}