using ProcraStop.Domain.StudyTechniques.Enums;

namespace ProcraStop.Domain.StudyTechniques.Entities;

public sealed class AcademicHelpRequest
{
    private readonly List<AcademicHelpEvent> _history = [];
    private AcademicHelpRequest() { }

    public Guid Id { get; private set; }
    public Guid? TaskId { get; private set; }
    public Guid? CourseId { get; private set; }
    public string Topic { get; private set; } = string.Empty;
    public string Question { get; private set; } = string.Empty;
    public HelpChannel Channel { get; private set; }
    public string? ContactName { get; private set; }
    public HelpRequestStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? RequestedAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }
    public DateTime? ReminderAtUtc { get; private set; }
    public string? Response { get; private set; }
    public string? Solution { get; private set; }
    public string? Notes { get; private set; }
    public string? ResourceUsed { get; private set; }
    public IReadOnlyList<AcademicHelpEvent> History => _history;

    public static AcademicHelpRequest Create(
        Guid? taskId,
        Guid? courseId,
        string topic,
        string question,
        HelpChannel channel,
        string? contactName)
    {
        if (string.IsNullOrWhiteSpace(question))
            throw new ArgumentException("Escribe la duda que quieres consultar.", nameof(question));
        if (question.Trim().Length > 2000)
            throw new ArgumentException("La duda debe tener como maximo 2000 caracteres.", nameof(question));
        if (topic.Trim().Length > 200)
            throw new ArgumentException("El tema debe tener como maximo 200 caracteres.", nameof(topic));
        if (contactName?.Trim().Length > 150)
            throw new ArgumentException("El nombre debe tener como maximo 150 caracteres.", nameof(contactName));
        if (!Enum.IsDefined(channel))
            throw new ArgumentOutOfRangeException(nameof(channel));

        var request = new AcademicHelpRequest
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            CourseId = courseId,
            Topic = string.IsNullOrWhiteSpace(topic) ? "Tema libre" : topic.Trim(),
            Question = question.Trim(),
            Channel = channel,
            ContactName = string.IsNullOrWhiteSpace(contactName) ? null : contactName.Trim(),
            Status = HelpRequestStatus.Planned,
            CreatedAtUtc = DateTime.UtcNow
        };
        request.AddEvent(AcademicHelpEventKind.Created);
        return request;
    }

    public void UpdateDetails(Guid? taskId, Guid? courseId, string topic, string question,
        HelpChannel channel, string? contactName)
    {
        Validate(topic, question, channel, contactName);
        TaskId = taskId;
        CourseId = courseId;
        Topic = string.IsNullOrWhiteSpace(topic) ? "Tema libre" : topic.Trim();
        Question = question.Trim();
        Channel = channel;
        ContactName = string.IsNullOrWhiteSpace(contactName) ? null : contactName.Trim();
        AddEvent(AcademicHelpEventKind.Edited);
    }

    public void MarkRequested()
    {
        if (Status != HelpRequestStatus.Planned)
            throw new InvalidOperationException("La consulta ya fue registrada como realizada.");
        Status = HelpRequestStatus.Requested;
        RequestedAtUtc = DateTime.UtcNow;
        AddEvent(AcademicHelpEventKind.Requested);
    }

    public void MarkResolved()
    {
        if (Status != HelpRequestStatus.Requested)
            throw new InvalidOperationException("Primero registra que realizaste la consulta.");
        Status = HelpRequestStatus.Resolved;
        ResolvedAtUtc = DateTime.UtcNow;
        ReminderAtUtc = null;
        AddEvent(AcademicHelpEventKind.Resolved);
    }

    public void ScheduleReminder(DateTime? reminderAtUtc)
    {
        if (Status is HelpRequestStatus.Resolved or HelpRequestStatus.Cancelled or HelpRequestStatus.Archived)
            throw new InvalidOperationException("Solo puedes recordar consultas pendientes.");
        if (reminderAtUtc.HasValue && reminderAtUtc.Value <= DateTime.UtcNow)
            throw new ArgumentException("El recordatorio debe ser futuro.", nameof(reminderAtUtc));
        ReminderAtUtc = reminderAtUtc;
        if (reminderAtUtc.HasValue) AddEvent(AcademicHelpEventKind.ReminderScheduled);
    }

    public void RecordOutcome(string? response, string? solution, string? notes, string? resourceUsed)
    {
        Response = Clean(response, 2000, "La respuesta");
        Solution = Clean(solution, 2000, "La solución");
        Notes = Clean(notes, 2000, "Las notas");
        ResourceUsed = Clean(resourceUsed, 500, "El recurso");
        if (Response is null && Solution is null && Notes is null && ResourceUsed is null)
            throw new ArgumentException("Registra al menos un resultado de la consulta.");
        AddEvent(AcademicHelpEventKind.OutcomeRecorded);
    }

    public void Cancel()
    {
        if (Status is HelpRequestStatus.Cancelled or HelpRequestStatus.Archived)
            throw new InvalidOperationException("La consulta ya está cerrada.");
        Status = HelpRequestStatus.Cancelled;
        ReminderAtUtc = null;
        AddEvent(AcademicHelpEventKind.Cancelled);
    }

    public void Archive()
    {
        if (Status == HelpRequestStatus.Archived)
            throw new InvalidOperationException("La consulta ya está archivada.");
        Status = HelpRequestStatus.Archived;
        ReminderAtUtc = null;
        AddEvent(AcademicHelpEventKind.Archived);
    }

    public void Reopen()
    {
        if (Status is not (HelpRequestStatus.Cancelled or HelpRequestStatus.Archived or HelpRequestStatus.Resolved))
            throw new InvalidOperationException("Solo puedes reabrir una consulta cerrada.");
        Status = HelpRequestStatus.Planned;
        RequestedAtUtc = null;
        ResolvedAtUtc = null;
        AddEvent(AcademicHelpEventKind.Reopened);
    }

    public static AcademicHelpRequest Rehydrate(
        Guid id, Guid? taskId, Guid? courseId, string topic, string question,
        HelpChannel channel, string? contactName, HelpRequestStatus status,
        DateTime createdAtUtc, DateTime? requestedAtUtc, DateTime? resolvedAtUtc,
        DateTime? reminderAtUtc = null, string? response = null, string? solution = null,
        string? notes = null, string? resourceUsed = null,
        IEnumerable<AcademicHelpEvent>? history = null)
    {
        var request = new AcademicHelpRequest
        {
            Id = id,
            TaskId = taskId,
            CourseId = courseId,
            Topic = topic,
            Question = question,
            Channel = channel,
            ContactName = contactName,
            Status = status,
            CreatedAtUtc = createdAtUtc,
            RequestedAtUtc = requestedAtUtc,
            ResolvedAtUtc = resolvedAtUtc
            ,ReminderAtUtc = reminderAtUtc
            ,Response = response
            ,Solution = solution
            ,Notes = notes
            ,ResourceUsed = resourceUsed
        };
        request._history.AddRange(history ?? []);
        if (request._history.Count == 0)
            request._history.Add(new AcademicHelpEvent(AcademicHelpEventKind.Created, createdAtUtc));
        return request;
    }

    private void AddEvent(AcademicHelpEventKind kind) =>
        _history.Add(new AcademicHelpEvent(kind, DateTime.UtcNow));

    private static string? Clean(string? value, int max, string label)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var clean = value.Trim();
        if (clean.Length > max) throw new ArgumentException($"{label} debe tener como máximo {max} caracteres.");
        return clean;
    }

    private static void Validate(string topic, string question, HelpChannel channel, string? contactName)
    {
        if (string.IsNullOrWhiteSpace(question))
            throw new ArgumentException("Escribe la duda que quieres consultar.", nameof(question));
        if (question.Trim().Length > 2000)
            throw new ArgumentException("La duda debe tener como maximo 2000 caracteres.", nameof(question));
        if (topic.Trim().Length > 200)
            throw new ArgumentException("El tema debe tener como maximo 200 caracteres.", nameof(topic));
        if (contactName?.Trim().Length > 150)
            throw new ArgumentException("El nombre debe tener como maximo 150 caracteres.", nameof(contactName));
        if (!Enum.IsDefined(channel))
            throw new ArgumentOutOfRangeException(nameof(channel));
    }
}
