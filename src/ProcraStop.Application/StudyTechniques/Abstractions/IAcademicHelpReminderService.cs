namespace ProcraStop.Application.StudyTechniques.Abstractions;

public interface IAcademicHelpReminderService
{
    Task ScheduleAsync(Guid requestId, string topic, DateTime reminderAtUtc, CancellationToken ct = default);
    Task CancelAsync(Guid requestId, CancellationToken ct = default);
}
