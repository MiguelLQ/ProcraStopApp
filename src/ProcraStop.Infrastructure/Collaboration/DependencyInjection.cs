using Microsoft.Extensions.DependencyInjection;
using ProcraStop.Application.Collaboration.Abstractions;
using ProcraStop.Infrastructure.Collaboration.Repositories;

namespace ProcraStop.Infrastructure.Collaboration;

public static class DependencyInjection
{
    public static IServiceCollection AddCollaborationInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ICollaborativeProjectRepository, CollaborativeProjectRepository>();
        return services;
    }
}
