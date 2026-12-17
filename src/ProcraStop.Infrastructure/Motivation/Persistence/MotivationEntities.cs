namespace ProcraStop.Infrastructure.Motivation.Persistence;

public sealed class ProgressEventEntity
{
    public Guid Id { get; set; }
    public string Source { get; set; } = string.Empty;
    public string SourceKey { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Points { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}
public sealed class RewardEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Cost { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
public sealed class RewardRedemptionEntity
{
    public Guid Id { get; set; }
    public Guid RewardId { get; set; }
    public string RewardName { get; set; } = string.Empty;
    public int Cost { get; set; }
    public DateTime RedeemedAtUtc { get; set; }
}
