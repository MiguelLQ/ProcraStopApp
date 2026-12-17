namespace ProcraStop.Domain.Collaboration.Entities;

public sealed record CollaborativeAssignment(
    Guid Id, Guid TaskId, Guid? ParticipantId, DateTime AssignedAtUtc, DateTime? CompletedAtUtc);
