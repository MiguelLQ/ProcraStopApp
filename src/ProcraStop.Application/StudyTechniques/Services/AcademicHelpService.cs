using ProcraStop.Application.StudyTechniques.Abstractions;
using ProcraStop.Domain.StudyTechniques.Entities;
using ProcraStop.Domain.StudyTechniques.Enums;
using ProcraStop.Application.Motivation.Services;

namespace ProcraStop.Application.StudyTechniques.Services;

public sealed class AcademicHelpService
{
    private readonly IAcademicHelpRepository _repository;
    private readonly IAcademicHelpReminderService? _reminders;
    private readonly MotivationService? _motivation;

    public AcademicHelpService(IAcademicHelpRepository repository, IAcademicHelpReminderService? reminders = null, MotivationService? motivation = null)
    {
        _repository = repository;
        _reminders = reminders;
        _motivation = motivation;
    }

    public async Task<Guid> PlanAsync(
        Guid? taskId, Guid? courseId, string topic, string question,
        HelpChannel channel, string? contactName, CancellationToken ct = default)
    {
        var request = AcademicHelpRequest.Create(
            taskId, courseId, topic, question, channel, contactName);
        await _repository.AddAsync(request, ct);
        return request.Id;
    }

    public Task<IReadOnlyList<AcademicHelpRequest>> GetRecentAsync(CancellationToken ct = default)
        => _repository.GetRecentAsync(ct);

    public Task<AcademicHelpRequest?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _repository.GetByIdAsync(id, ct);

    public async Task UpdateAsync(Guid id, Guid? taskId, Guid? courseId, string topic,
        string question, HelpChannel channel, string? contactName, CancellationToken ct = default)
    {
        var request = await GetRequiredAsync(id, ct);
        request.UpdateDetails(taskId, courseId, topic, question, channel, contactName);
        await _repository.UpdateAsync(request, ct);
    }

    public async Task MarkRequestedAsync(Guid id, CancellationToken ct = default)
    {
        var request = await _repository.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Consulta no encontrada.");
        request.MarkRequested();
        await _repository.UpdateAsync(request, ct);
    }

    public async Task MarkResolvedAsync(Guid id, CancellationToken ct = default)
    {
        var request = await _repository.GetByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Consulta no encontrada.");
        request.MarkResolved();
        await _repository.UpdateAsync(request, ct);
        if (_reminders is not null) await _reminders.CancelAsync(id, ct);
        if (_motivation is not null)
            await _motivation.RecordAsync("AcademicHelp", id.ToString("D"), "Resolved", "Resolviste una consulta académica", 8, ct);
    }

    public async Task ScheduleReminderAsync(Guid id, DateTime? reminderAtLocal, CancellationToken ct = default)
    {
        var request = await GetRequiredAsync(id, ct);
        var utc = reminderAtLocal.HasValue ? reminderAtLocal.Value.ToUniversalTime() : (DateTime?)null;
        request.ScheduleReminder(utc);
        await _repository.UpdateAsync(request, ct);
        if (_reminders is null) return;
        if (utc.HasValue) await _reminders.ScheduleAsync(id, request.Topic, utc.Value, ct);
        else await _reminders.CancelAsync(id, ct);
    }

    public async Task RecordOutcomeAsync(Guid id, string? response, string? solution,
        string? notes, string? resourceUsed, CancellationToken ct = default)
    {
        var request = await GetRequiredAsync(id, ct);
        request.RecordOutcome(response, solution, notes, resourceUsed);
        await _repository.UpdateAsync(request, ct);
    }

    public Task CancelAsync(Guid id, CancellationToken ct = default) =>
        ChangeAsync(id, request => request.Cancel(), ct);

    public Task ArchiveAsync(Guid id, CancellationToken ct = default) =>
        ChangeAsync(id, request => request.Archive(), ct);

    public Task ReopenAsync(Guid id, CancellationToken ct = default) =>
        ChangeAsync(id, request => request.Reopen(), ct);

    private async Task ChangeAsync(Guid id, Action<AcademicHelpRequest> change, CancellationToken ct)
    {
        var request = await GetRequiredAsync(id, ct);
        change(request);
        await _repository.UpdateAsync(request, ct);
        if (request.ReminderAtUtc is null && _reminders is not null)
            await _reminders.CancelAsync(id, ct);
    }

    private async Task<AcademicHelpRequest> GetRequiredAsync(Guid id, CancellationToken ct) =>
        await _repository.GetByIdAsync(id, ct)
        ?? throw new InvalidOperationException("Consulta no encontrada.");
}
