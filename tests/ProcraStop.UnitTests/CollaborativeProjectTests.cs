using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProcraStop.Application.Collaboration.Services;
using ProcraStop.Domain.Collaboration.Entities;
using ProcraStop.Infrastructure.DBContext;

namespace ProcraStop.UnitTests;

public sealed class CollaborativeProjectTests
{
    [Fact]
    public void Project_assigns_existing_work_to_a_registered_participant()
    {
        var project = CollaborativeProject.Create("Informe final", "Entregar investigación", DateTime.Today.AddDays(7));
        var member = project.AddParticipant("Ana", "Coordinador");
        var assignment = project.Assign(Guid.NewGuid(), member.Id);

        project.CompleteAssignment(assignment.Id);

        Assert.Single(project.Participants);
        Assert.Single(project.Assignments);
        Assert.NotNull(project.Assignments[0].CompletedAtUtc);
        Assert.Throws<InvalidOperationException>(() => project.Assign(project.Assignments[0].TaskId, member.Id));
    }

    [Fact]
    public async Task Project_is_persisted_locally_with_team_and_assignments()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var services = new ServiceCollection();
        services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(connection));
        ProcraStop.Application.Collaboration.DependencyInjection.AddCollaborationApplication(services);
        ProcraStop.Infrastructure.Collaboration.DependencyInjection.AddCollaborationInfrastructure(services);
        using var provider = services.BuildServiceProvider();
        PersistenceDependencyInjection.InitializeDatabase(provider);
        var service = provider.GetRequiredService<CollaborativeProjectService>();

        var id = await service.CreateAsync("Proyecto de ciencias", "Presentación grupal", null);
        await service.AddParticipantAsync(id, "Luis", "Presentación");
        var saved = Assert.Single(await service.GetAllAsync());

        Assert.Equal("Proyecto de ciencias", saved.Name);
        Assert.Equal("Luis", Assert.Single(saved.Participants).Name);
    }
}
