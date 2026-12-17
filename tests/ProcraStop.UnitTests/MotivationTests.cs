using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProcraStop.Application.Motivation.Services;
using ProcraStop.Domain.Motivation.Entities;
using ProcraStop.Infrastructure.DBContext;

namespace ProcraStop.UnitTests;

public sealed class MotivationTests
{
    [Fact]
    public void Reward_enforces_a_safe_cost_range()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Reward.Create("Descanso", 1));
        Assert.Equal("Descanso", Reward.Create("  Descanso  ", 20).Name);
    }

    [Fact]
    public async Task Progress_is_idempotent_and_reward_redemption_updates_balance()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var services = new ServiceCollection();
        services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(connection));
        ProcraStop.Application.Motivation.DependencyInjection.AddMotivationApplication(services);
        ProcraStop.Infrastructure.Motivation.DependencyInjection.AddMotivationInfrastructure(services);
        using var provider = services.BuildServiceProvider();
        PersistenceDependencyInjection.InitializeDatabase(provider);
        var service = provider.GetRequiredService<MotivationService>();

        Assert.True(await service.RecordAsync("Tasks", "task-1", "Completed", "Tarea terminada", 15));
        Assert.False(await service.RecordAsync("Tasks", "task-1", "Completed", "Tarea terminada", 15));
        var rewardId = await service.CreateRewardAsync("Pausa consciente", 10);
        await service.RedeemAsync(rewardId);

        var summary = await service.GetSummaryAsync();
        Assert.Equal(5, summary.Balance);
        Assert.Single(summary.RecentProgress);
        Assert.Single(summary.RecentRedemptions);
    }
}
