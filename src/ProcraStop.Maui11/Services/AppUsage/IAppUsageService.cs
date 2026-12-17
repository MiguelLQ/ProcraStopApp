namespace ProcraStop.Maui11.Services.AppUsage;

public interface IAppUsageService
{
    bool IsSupported { get; }
    Task<bool> HasPermissionAsync();
    Task OpenPermissionSettingsAsync();
    Task<AppUsageReport> GetReportAsync(int days, CancellationToken ct = default);
}

public sealed record AppUsageReport(
    TimeSpan TotalTime,
    IReadOnlyList<AppUsageEntry> Applications,
    IReadOnlyList<DailyUsageEntry> DailyUsage);

public sealed record AppUsageEntry(
    string PackageName,
    string Name,
    string Category,
    TimeSpan Duration,
    DateTime? LastUsed,
    byte[]? IconPng);

public sealed record DailyUsageEntry(DateTime Date, TimeSpan Duration);

public sealed class UnsupportedAppUsageService : IAppUsageService
{
    public bool IsSupported => false;
    public Task<bool> HasPermissionAsync() => Task.FromResult(false);
    public Task OpenPermissionSettingsAsync() => Task.CompletedTask;
    public Task<AppUsageReport> GetReportAsync(int days, CancellationToken ct = default) =>
        Task.FromResult(new AppUsageReport(TimeSpan.Zero, [], []));
}
