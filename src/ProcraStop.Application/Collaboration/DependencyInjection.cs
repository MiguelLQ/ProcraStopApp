using Microsoft.Extensions.DependencyInjection;
using ProcraStop.Application.Collaboration.Services;

namespace ProcraStop.Application.Collaboration;

public static class DependencyInjection
{
    public static IServiceCollection AddCollaborationApplication(this IServiceCollection services)
    {
        services.AddScoped<CollaborativeProjectService>();
        return services;
    }
}
