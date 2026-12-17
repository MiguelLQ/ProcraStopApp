using Microsoft.EntityFrameworkCore;
using ProcraStop.Application.StudyTechniques.Abstractions;
using ProcraStop.Domain.StudyTechniques.Entities;
using ProcraStop.Domain.StudyTechniques.Enums;
using ProcraStop.Infrastructure.DBContext;
using ProcraStop.Infrastructure.StudyTechniques.Persistence.Entities;
using System.Text.Json;

namespace ProcraStop.Infrastructure.StudyTechniques.Repositories;

internal sealed class AcademicHelpRepository : IAcademicHelpRepository
{
    private readonly IDbContextFactory<AppDbContext> _factory;

    public AcademicHelpRepository(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public async Task AddAsync(AcademicHelpRequest request, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.AcademicHelpRequests.Add(ToEntity(request));
        await db.SaveChangesAsync(ct);
    }

    public async Task<AcademicHelpRequest?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.AcademicHelpRequests.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return entity is null ? null : ToDomain(entity);
    }

    public async Task<IReadOnlyList<AcademicHelpRequest>> GetRecentAsync(CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entities = await db.AcademicHelpRequests.AsNoTracking()
            .OrderBy(x => x.Status == (int)HelpRequestStatus.Resolved)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Take(50)
            .ToListAsync(ct);
        return entities.Select(ToDomain).ToArray();
    }

    public async Task UpdateAsync(AcademicHelpRequest request, CancellationToken ct)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.AcademicHelpRequests.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new InvalidOperationException("Consulta no encontrada.");
        entity.Status = (int)request.Status;
        entity.TaskId = request.TaskId;
        entity.CourseId = request.CourseId;
        entity.Topic = request.Topic;
        entity.Question = request.Question;
        entity.Channel = (int)request.Channel;
        entity.ContactName = request.ContactName;
        entity.RequestedAtUtc = request.RequestedAtUtc;
        entity.ResolvedAtUtc = request.ResolvedAtUtc;
        entity.HistoryJson = JsonSerializer.Serialize(request.History);
        entity.ReminderAtUtc = request.ReminderAtUtc;
        entity.Response = request.Response;
        entity.Solution = request.Solution;
        entity.Notes = request.Notes;
        entity.ResourceUsed = request.ResourceUsed;
        await db.SaveChangesAsync(ct);
    }

    private static AcademicHelpRequestEntity ToEntity(AcademicHelpRequest x) => new()
    {
        Id = x.Id,
        TaskId = x.TaskId,
        CourseId = x.CourseId,
        Topic = x.Topic,
        Question = x.Question,
        Channel = (int)x.Channel,
        ContactName = x.ContactName,
        Status = (int)x.Status,
        CreatedAtUtc = x.CreatedAtUtc,
        RequestedAtUtc = x.RequestedAtUtc,
        ResolvedAtUtc = x.ResolvedAtUtc,
        HistoryJson = JsonSerializer.Serialize(x.History),
        ReminderAtUtc = x.ReminderAtUtc,
        Response = x.Response,
        Solution = x.Solution,
        Notes = x.Notes,
        ResourceUsed = x.ResourceUsed
    };

    private static AcademicHelpRequest ToDomain(AcademicHelpRequestEntity x) =>
        AcademicHelpRequest.Rehydrate(
            x.Id, x.TaskId, x.CourseId, x.Topic, x.Question,
            (HelpChannel)x.Channel, x.ContactName, (HelpRequestStatus)x.Status,
            x.CreatedAtUtc, x.RequestedAtUtc, x.ResolvedAtUtc,
            x.ReminderAtUtc, x.Response, x.Solution, x.Notes, x.ResourceUsed,
            JsonSerializer.Deserialize<AcademicHelpEvent[]>(x.HistoryJson) ?? []);
}
