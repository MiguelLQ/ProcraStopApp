namespace ProcraStop.Infrastructure.Collaboration.Persistence;

public sealed class CollaborativeProjectEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Objective { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool IsArchived { get; set; }
    public string ParticipantsJson { get; set; } = "[]";
    public string AssignmentsJson { get; set; } = "[]";
}
