using ProcraStop.Domain.Motivation.Entities;

namespace ProcraStop.Application.Motivation.DTOs;

public sealed record MotivationSummaryDto(
    int Balance, int EarnedToday, Reward? NextReward, int PointsToNext,
    double NextProgress, IReadOnlyList<Reward> Rewards,
    IReadOnlyList<ProgressEvent> RecentProgress, IReadOnlyList<RewardRedemption> RecentRedemptions);
