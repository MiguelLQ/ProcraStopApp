using Microsoft.Extensions.DependencyInjection;
using ProcraStop.Application.Motivation.Abstractions;
using ProcraStop.Infrastructure.Motivation.Repositories;

namespace ProcraStop.Infrastructure.Motivation;

public static class DependencyInjection
{
    public static IServiceCollection AddMotivationInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IMotivationRepository, MotivationRepository>();
        return services;
    }
}
