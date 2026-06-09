using Microsoft.Extensions.DependencyInjection;
using TicketSystem.Application.Common.Metrics;
using TicketSystem.Application.Services;

namespace TicketSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMetrics();
        services.AddSingleton<AppMetrics>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IAdminService, AdminService>();
        return services;
    }
}
