using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProcraStop.Application.Collaboration.Abstractions;
using ProcraStop.Domain.Collaboration.Entities;
using ProcraStop.Infrastructure.Collaboration.Persistence;
using ProcraStop.Infrastructure.DBContext;

namespace ProcraStop.Infrastructure.Collaboration.Repositories;

internal sealed class CollaborativeProjectRepository(IDbContextFactory<AppDbContext> factory) : ICollaborativeProjectRepository
{
    public async Task<IReadOnlyList<CollaborativeProject>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var rows = await db.CollaborativeProjects.AsNoTracking().Where(x => !x.IsArchived)
            .OrderBy(x => x.DueDate == null).ThenBy(x => x.DueDate).ThenByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        return rows.Select(ToDomain).ToArray();
    }

    public async Task<CollaborativeProject?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.CollaborativeProjects.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return row is null ? null : ToDomain(row);
    }

    public async Task AddAsync(CollaborativeProject project, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.CollaborativeProjects.Add(ToEntity(project));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(CollaborativeProject project, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.CollaborativeProjects.FirstOrDefaultAsync(x => x.Id == project.Id, ct)
            ?? throw new InvalidOperationException("Proyecto colaborativo no encontrado.");
        row.Name = project.Name; row.Objective = project.Objective; row.DueDate = project.DueDate; row.IsArchived = project.IsArchived;
        row.ParticipantsJson = JsonSerializer.Serialize(project.Participants);
        row.AssignmentsJson = JsonSerializer.Serialize(project.Assignments);
        await db.SaveChangesAsync(ct);
    }

    private static CollaborativeProjectEntity ToEntity(CollaborativeProject x) => new()
    {
        Id = x.Id, Name = x.Name, Objective = x.Objective, DueDate = x.DueDate,
        CreatedAtUtc = x.CreatedAtUtc, IsArchived = x.IsArchived,
        ParticipantsJson = JsonSerializer.Serialize(x.Participants), AssignmentsJson = JsonSerializer.Serialize(x.Assignments)
    };

    private static CollaborativeProject ToDomain(CollaborativeProjectEntity x) => CollaborativeProject.Rehydrate(
        x.Id, x.Name, x.Objective, x.DueDate, x.CreatedAtUtc, x.IsArchived,
        JsonSerializer.Deserialize<CollaborativeParticipant[]>(x.ParticipantsJson) ?? [],
        JsonSerializer.Deserialize<CollaborativeAssignment[]>(x.AssignmentsJson) ?? []);
}
