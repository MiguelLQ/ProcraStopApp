using Microsoft.EntityFrameworkCore;
using ProcraStop.Application.Motivation.Abstractions;
using ProcraStop.Domain.Motivation.Entities;
using ProcraStop.Infrastructure.DBContext;
using ProcraStop.Infrastructure.Motivation.Persistence;

namespace ProcraStop.Infrastructure.Motivation.Repositories;

internal sealed class MotivationRepository(IDbContextFactory<AppDbContext> factory) : IMotivationRepository
{
    public async Task<bool> AddProgressIfMissingAsync(ProgressEvent item, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        if (await db.ProgressEvents.AnyAsync(x => x.Source == item.Source && x.SourceKey == item.SourceKey && x.Kind == item.Kind, ct)) return false;
        db.ProgressEvents.Add(new ProgressEventEntity { Id = item.Id, Source = item.Source, SourceKey = item.SourceKey, Kind = item.Kind, Description = item.Description, Points = item.Points, OccurredAtUtc = item.OccurredAtUtc });
        try { await db.SaveChangesAsync(ct); return true; }
        catch (DbUpdateException) { return false; }
    }

    public async Task<IReadOnlyList<ProgressEvent>> GetProgressAsync(int take, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ProgressEvents.AsNoTracking().OrderByDescending(x => x.OccurredAtUtc).Take(take)
            .Select(x => new ProgressEvent(x.Id, x.Source, x.SourceKey, x.Kind, x.Description, x.Points, x.OccurredAtUtc)).ToArrayAsync(ct);
    }
    public async Task<IReadOnlyList<Reward>> GetRewardsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var rows = await db.Rewards.AsNoTracking().OrderBy(x => x.Cost).ToArrayAsync(ct);
        return rows.Select(x => Reward.Rehydrate(x.Id, x.Name, x.Cost, x.IsActive, x.CreatedAtUtc)).ToArray();
    }
    public async Task<Reward?> GetRewardAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var x = await db.Rewards.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return x is null ? null : Reward.Rehydrate(x.Id, x.Name, x.Cost, x.IsActive, x.CreatedAtUtc);
    }
    public async Task AddRewardAsync(Reward x, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Rewards.Add(new RewardEntity { Id = x.Id, Name = x.Name, Cost = x.Cost, IsActive = x.IsActive, CreatedAtUtc = x.CreatedAtUtc });
        await db.SaveChangesAsync(ct);
    }
    public async Task UpdateRewardAsync(Reward x, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var row = await db.Rewards.FirstAsync(y => y.Id == x.Id, ct);
        row.Name = x.Name; row.Cost = x.Cost; row.IsActive = x.IsActive;
        await db.SaveChangesAsync(ct);
    }
    public async Task<IReadOnlyList<RewardRedemption>> GetRedemptionsAsync(int take, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.RewardRedemptions.AsNoTracking().OrderByDescending(x => x.RedeemedAtUtc).Take(take)
            .Select(x => new RewardRedemption(x.Id, x.RewardId, x.RewardName, x.Cost, x.RedeemedAtUtc)).ToArrayAsync(ct);
    }
    public async Task AddRedemptionAsync(RewardRedemption x, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.RewardRedemptions.Add(new RewardRedemptionEntity { Id = x.Id, RewardId = x.RewardId, RewardName = x.RewardName, Cost = x.Cost, RedeemedAtUtc = x.RedeemedAtUtc });
        await db.SaveChangesAsync(ct);
    }
}
