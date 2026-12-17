namespace ProcraStop.Domain.Collaboration.Entities;

public sealed class CollaborativeProject
{
    private readonly List<CollaborativeParticipant> _participants = [];
    private readonly List<CollaborativeAssignment> _assignments = [];
    private CollaborativeProject() { }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Objective { get; private set; }
    public DateTime? DueDate { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public bool IsArchived { get; private set; }
    public IReadOnlyList<CollaborativeParticipant> Participants => _participants;
    public IReadOnlyList<CollaborativeAssignment> Assignments => _assignments;

    public static CollaborativeProject Create(string name, string? objective, DateTime? dueDate)
    {
        Validate(name, objective);
        return new CollaborativeProject
        {
            Id = Guid.NewGuid(), Name = name.Trim(), Objective = Clean(objective),
            DueDate = dueDate, CreatedAtUtc = DateTime.UtcNow
        };
    }

    public CollaborativeParticipant AddParticipant(string name, string? role)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Escribe el nombre del integrante.", nameof(name));
        if (name.Trim().Length > 120) throw new ArgumentException("El nombre debe tener máximo 120 caracteres.", nameof(name));
        if (_participants.Any(x => string.Equals(x.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Este integrante ya pertenece al proyecto.");
        var participant = new CollaborativeParticipant(Guid.NewGuid(), name.Trim(), Clean(role) ?? "Integrante");
        _participants.Add(participant);
        return participant;
    }

    public CollaborativeAssignment Assign(Guid taskId, Guid? participantId)
    {
        if (taskId == Guid.Empty) throw new ArgumentException("Selecciona una actividad.", nameof(taskId));
        if (participantId.HasValue && _participants.All(x => x.Id != participantId.Value))
            throw new InvalidOperationException("El responsable no pertenece al proyecto.");
        if (_assignments.Any(x => x.TaskId == taskId))
            throw new InvalidOperationException("La actividad ya está vinculada a este proyecto.");
        var assignment = new CollaborativeAssignment(Guid.NewGuid(), taskId, participantId, DateTime.UtcNow, null);
        _assignments.Add(assignment);
        return assignment;
    }

    public void CompleteAssignment(Guid assignmentId)
    {
        var index = _assignments.FindIndex(x => x.Id == assignmentId);
        if (index < 0) throw new InvalidOperationException("Asignación no encontrada.");
        var item = _assignments[index];
        _assignments[index] = item with { CompletedAtUtc = item.CompletedAtUtc.HasValue ? null : DateTime.UtcNow };
    }

    public void Archive() => IsArchived = true;

    public static CollaborativeProject Rehydrate(Guid id, string name, string? objective,
        DateTime? dueDate, DateTime createdAtUtc, bool isArchived,
        IEnumerable<CollaborativeParticipant>? participants, IEnumerable<CollaborativeAssignment>? assignments)
    {
        var project = new CollaborativeProject { Id = id, Name = name, Objective = objective, DueDate = dueDate, CreatedAtUtc = createdAtUtc, IsArchived = isArchived };
        project._participants.AddRange(participants ?? []);
        project._assignments.AddRange(assignments ?? []);
        return project;
    }

    private static void Validate(string name, string? objective)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Escribe el nombre del proyecto.", nameof(name));
        if (name.Trim().Length > 160) throw new ArgumentException("El nombre debe tener máximo 160 caracteres.", nameof(name));
        if (objective?.Trim().Length > 1000) throw new ArgumentException("El objetivo debe tener máximo 1000 caracteres.", nameof(objective));
    }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
