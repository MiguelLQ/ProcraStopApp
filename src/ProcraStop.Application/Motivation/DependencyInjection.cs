using Microsoft.Extensions.DependencyInjection;
using ProcraStop.Application.Motivation.Services;

namespace ProcraStop.Application.Motivation;

public static class DependencyInjection
{
    public static IServiceCollection AddMotivationApplication(this IServiceCollection services)
    {
        services.AddScoped<MotivationService>();
        return services;
    }
}
