namespace ProcraStop.Domain.Motivation.Entities;

public sealed record RewardRedemption(Guid Id, Guid RewardId, string RewardName, int Cost, DateTime RedeemedAtUtc);
