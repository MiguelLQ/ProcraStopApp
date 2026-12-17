using Android.App;
using Android.App.Usage;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Provider;
using ProcraStop.Maui11.Services.AppUsage;

namespace ProcraStop.Maui11.Platforms.Android.Services;

public sealed class AndroidAppUsageService : IAppUsageService
{
    private readonly Context _context = global::Android.App.Application.Context;
    public bool IsSupported => true;

    public Task<bool> HasPermissionAsync()
    {
        var operations = (AppOpsManager?)_context.GetSystemService(Context.AppOpsService);
        var mode = operations?.CheckOpNoThrow(
            AppOpsManager.OpstrGetUsageStats!, Process.MyUid(), _context.PackageName!);
        return Task.FromResult(mode == AppOpsManagerMode.Allowed);
    }

    public Task OpenPermissionSettingsAsync()
    {
        var intent = new Intent(Settings.ActionUsageAccessSettings);
        intent.AddFlags(ActivityFlags.NewTask);
        _context.StartActivity(intent);
        return Task.CompletedTask;
    }

    public Task<AppUsageReport> GetReportAsync(int days, CancellationToken ct = default) =>
        Task.Run(() => ReadReport(Math.Clamp(days, 1, 30), ct), ct);

    private AppUsageReport ReadReport(int days, CancellationToken ct)
    {
        var manager = (UsageStatsManager?)_context.GetSystemService(Context.UsageStatsService)
            ?? throw new InvalidOperationException("Android no entregó el servicio de uso.");
        var end = DateTime.Now;
        var start = end.Date.AddDays(-(days - 1));
        var aggregate = manager.QueryAndAggregateUsageStats(ToUnixMilliseconds(start), ToUnixMilliseconds(end));
        var applications = (aggregate?.Values ?? Enumerable.Empty<UsageStats>())
            .Where(x => x.TotalTimeInForeground > 0 && x.PackageName != _context.PackageName)
            .Select(x => new AppUsageEntry(
                x.PackageName ?? "app",
                ResolveName(x.PackageName),
                Categorize(x.PackageName),
                TimeSpan.FromMilliseconds(x.TotalTimeInForeground),
                x.LastTimeUsed > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(x.LastTimeUsed).LocalDateTime : null,
                ResolveIcon(x.PackageName)))
            .OrderByDescending(x => x.Duration)
            .ToArray();

        var daily = new List<DailyUsageEntry>(days);
        for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
        {
            ct.ThrowIfCancellationRequested();
            var dayEnd = date == end.Date ? end : date.AddDays(1);
            var stats = manager.QueryAndAggregateUsageStats(ToUnixMilliseconds(date), ToUnixMilliseconds(dayEnd));
            daily.Add(new DailyUsageEntry(date,
                TimeSpan.FromMilliseconds((stats?.Values ?? Enumerable.Empty<UsageStats>())
                    .Where(x => x.PackageName != _context.PackageName)
                    .Sum(x => x.TotalTimeInForeground))));
        }

        return new AppUsageReport(TimeSpan.FromTicks(applications.Sum(x => x.Duration.Ticks)), applications, daily);
    }

    private string ResolveName(string? packageName)
    {
        if (string.IsNullOrWhiteSpace(packageName)) return "Aplicación";
        try
        {
            var info = _context.PackageManager?.GetApplicationInfo(packageName, PackageInfoFlags.MetaData);
            return info is null ? FriendlyPackageName(packageName) :
                _context.PackageManager?.GetApplicationLabel(info) ?? FriendlyPackageName(packageName);
        }
        catch (PackageManager.NameNotFoundException) { return FriendlyPackageName(packageName); }
    }

    private byte[]? ResolveIcon(string? packageName)
    {
        if (string.IsNullOrWhiteSpace(packageName)) return null;
        try
        {
            using var drawable = _context.PackageManager?.GetApplicationIcon(packageName);
            if (drawable is null) return null;
            using var bitmap = Bitmap.CreateBitmap(96, 96, Bitmap.Config.Argb8888!);
            using var canvas = new Canvas(bitmap);
            drawable.SetBounds(0, 0, 96, 96);
            drawable.Draw(canvas);
            using var stream = new MemoryStream();
            bitmap.Compress(Bitmap.CompressFormat.Png!, 90, stream);
            return stream.ToArray();
        }
        catch (PackageManager.NameNotFoundException) { return null; }
    }

    private static string FriendlyPackageName(string value)
    {
        var segment = value.Split('.', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? value;
        return char.ToUpperInvariant(segment[0]) + segment[1..];
    }

    private static string Categorize(string? packageName)
    {
        var value = packageName?.ToLowerInvariant() ?? string.Empty;
        if (ContainsAny(value, "classroom", "moodle", "duolingo", "coursera", "khan", "office", "docs", "notion", "teams", "zoom")) return "Estudio";
        if (ContainsAny(value, "instagram", "facebook", "tiktok", "twitter", "whatsapp", "telegram", "discord", "snapchat")) return "Social";
        if (ContainsAny(value, "youtube", "netflix", "spotify", "twitch", "game", "music")) return "Entretenimiento";
        if (ContainsAny(value, "calendar", "mail", "drive", "calculator", "notes", "browser", "chrome")) return "Herramientas";
        return "Otros";
    }

    private static bool ContainsAny(string value, params string[] terms) => terms.Any(value.Contains);
    private static long ToUnixMilliseconds(DateTime value) => new DateTimeOffset(value).ToUnixTimeMilliseconds();
}
