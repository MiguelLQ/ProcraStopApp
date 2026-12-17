using ProcraStop.Domain.Motivation.Entities;

namespace ProcraStop.Application.Motivation.Abstractions;

public interface IMotivationRepository
{
    Task<bool> AddProgressIfMissingAsync(ProgressEvent item, CancellationToken ct = default);
    Task<IReadOnlyList<ProgressEvent>> GetProgressAsync(int take, CancellationToken ct = default);
    Task<IReadOnlyList<Reward>> GetRewardsAsync(CancellationToken ct = default);
    Task<Reward?> GetRewardAsync(Guid id, CancellationToken ct = default);
    Task AddRewardAsync(Reward reward, CancellationToken ct = default);
    Task UpdateRewardAsync(Reward reward, CancellationToken ct = default);
    Task<IReadOnlyList<RewardRedemption>> GetRedemptionsAsync(int take, CancellationToken ct = default);
    Task AddRedemptionAsync(RewardRedemption redemption, CancellationToken ct = default);
}
