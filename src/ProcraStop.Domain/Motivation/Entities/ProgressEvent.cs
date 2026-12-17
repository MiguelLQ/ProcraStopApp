namespace ProcraStop.Domain.Motivation.Entities;

public sealed record ProgressEvent(Guid Id, string Source, string SourceKey, string Kind,
    string Description, int Points, DateTime OccurredAtUtc);
