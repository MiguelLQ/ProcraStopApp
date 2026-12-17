using ProcraStop.Domain.StudyTechniques.Enums;

namespace ProcraStop.Domain.StudyTechniques.Entities;

public sealed record AcademicHelpEvent(AcademicHelpEventKind Kind, DateTime OccurredAtUtc);
