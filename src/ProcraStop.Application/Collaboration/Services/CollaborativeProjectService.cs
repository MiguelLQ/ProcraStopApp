using ProcraStop.Application.Collaboration.Abstractions;
using ProcraStop.Domain.Collaboration.Entities;
using ProcraStop.Application.Motivation.Services;

namespace ProcraStop.Application.Collaboration.Services;

public sealed class CollaborativeProjectService(ICollaborativeProjectRepository repository, MotivationService? motivation = null)
{
    public Task<IReadOnlyList<CollaborativeProject>> GetAllAsync(CancellationToken ct = default) => repository.GetAllAsync(ct);
    public Task<CollaborativeProject?> GetByIdAsync(Guid id, CancellationToken ct = default) => repository.GetByIdAsync(id, ct);

    public async Task<Guid> CreateAsync(string name, string? objective, DateTime? dueDate, CancellationToken ct = default)
    {
        var project = CollaborativeProject.Create(name, objective, dueDate);
        await repository.AddAsync(project, ct);
        return project.Id;
    }

    public Task AddParticipantAsync(Guid projectId, string name, string? role, CancellationToken ct = default) =>
        ChangeAsync(projectId, x => x.AddParticipant(name, role), ct);

    public Task AssignAsync(Guid projectId, Guid taskId, Guid? participantId, CancellationToken ct = default) =>
        ChangeAsync(projectId, x => x.Assign(taskId, participantId), ct);

    public async Task ToggleAssignmentAsync(Guid projectId, Guid assignmentId, CancellationToken ct = default)
    {
        var project = await repository.GetByIdAsync(projectId, ct) ?? throw new InvalidOperationException("Proyecto colaborativo no encontrado.");
        project.CompleteAssignment(assignmentId);
        await repository.UpdateAsync(project, ct);
        if (motivation is not null && project.Assignments.First(x => x.Id == assignmentId).CompletedAtUtc.HasValue)
            await motivation.RecordAsync("Collaboration", assignmentId.ToString("D"), "AssignmentCompleted",
                "Cumpliste una responsabilidad grupal", 10, ct);
    }

    public Task ArchiveAsync(Guid projectId, CancellationToken ct = default) =>
        ChangeAsync(projectId, x => x.Archive(), ct);

    private async Task ChangeAsync(Guid id, Action<CollaborativeProject> action, CancellationToken ct)
    {
        var project = await repository.GetByIdAsync(id, ct) ?? throw new InvalidOperationException("Proyecto colaborativo no encontrado.");
        action(project);
        await repository.UpdateAsync(project, ct);
    }
}
