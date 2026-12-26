using FluentValidation;
using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Services;
using SeatReservation.API.Core.Validators;

namespace SeatReservation.API.Core;

public static class ServiceRegistration
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<HoldSeatsValidator>();
        services.AddScoped<ISeatService, SeatService>();
        services.AddScoped<IReservationService, ReservationService>();

        return services;
    }
}