using ProcraStop.Application.Motivation.Abstractions;
using ProcraStop.Application.Motivation.DTOs;
using ProcraStop.Domain.Motivation.Entities;

namespace ProcraStop.Application.Motivation.Services;

public sealed class MotivationService(IMotivationRepository repository)
{
    public Task<bool> RecordAsync(string source, string sourceKey, string kind,
        string description, int points, CancellationToken ct = default)
    {
        if (points <= 0) return Task.FromResult(false);
        var item = new ProgressEvent(Guid.NewGuid(), source, sourceKey, kind,
            description, Math.Min(points, 100), DateTime.UtcNow);
        return repository.AddProgressIfMissingAsync(item, ct);
    }

    public async Task<Guid> CreateRewardAsync(string name, int cost, CancellationToken ct = default)
    {
        var reward = Reward.Create(name, cost);
        await repository.AddRewardAsync(reward, ct);
        return reward.Id;
    }

    public async Task RedeemAsync(Guid rewardId, CancellationToken ct = default)
    {
        var reward = await repository.GetRewardAsync(rewardId, ct)
            ?? throw new InvalidOperationException("Recompensa no encontrada.");
        if (!reward.IsActive) throw new InvalidOperationException("Esta recompensa ya no está disponible.");
        var summary = await GetSummaryAsync(ct);
        if (summary.Balance < reward.Cost)
            throw new InvalidOperationException($"Te faltan {reward.Cost - summary.Balance} puntos para canjearla.");
        await repository.AddRedemptionAsync(new RewardRedemption(
            Guid.NewGuid(), reward.Id, reward.Name, reward.Cost, DateTime.UtcNow), ct);
    }

    public async Task ArchiveRewardAsync(Guid rewardId, CancellationToken ct = default)
    {
        var reward = await repository.GetRewardAsync(rewardId, ct)
            ?? throw new InvalidOperationException("Recompensa no encontrada.");
        reward.Archive();
        await repository.UpdateRewardAsync(reward, ct);
    }

    public async Task<MotivationSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var progressTask = repository.GetProgressAsync(1000, ct);
        var rewardsTask = repository.GetRewardsAsync(ct);
        var redemptionsTask = repository.GetRedemptionsAsync(1000, ct);
        await Task.WhenAll(progressTask, rewardsTask, redemptionsTask);
        var progress = progressTask.Result;
        var redemptions = redemptionsTask.Result;
        var balance = Math.Max(0, progress.Sum(x => x.Points) - redemptions.Sum(x => x.Cost));
        var rewards = rewardsTask.Result.Where(x => x.IsActive).OrderBy(x => x.Cost).ToArray();
        var next = rewards.FirstOrDefault(x => x.Cost > balance) ?? rewards.LastOrDefault();
        var missing = next is null ? 0 : Math.Max(0, next.Cost - balance);
        var ratio = next is null || next.Cost == 0 ? 0 : Math.Min(1d, (double)balance / next.Cost);
        return new(balance,
            progress.Where(x => x.OccurredAtUtc.ToLocalTime().Date == DateTime.Today).Sum(x => x.Points),
            next, missing, ratio, rewards, progress.Take(30).ToArray(), redemptions.Take(20).ToArray());
    }
}
