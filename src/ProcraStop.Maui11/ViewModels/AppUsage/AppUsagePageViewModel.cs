using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProcraStop.Maui11.Services.AppUsage;

namespace ProcraStop.Maui11.ViewModels.AppUsage;

public partial class AppUsagePageViewModel(IAppUsageService service) : ObservableObject
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    public ObservableCollection<AppUsageRow> Applications { get; } = [];
    public ObservableCollection<DailyUsageRow> DailyUsage { get; } = [];

    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private bool hasPermission;
    [ObservableProperty] private bool isSupported = service.IsSupported;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string totalTimeText = "0 min";
    [ObservableProperty] private string topAppText = "Sin datos todavía";
    [ObservableProperty] private string periodText = "Últimos 7 días";
    [ObservableProperty] private string recommendationText = "Activa el acceso para recibir recomendaciones privadas.";
    [ObservableProperty] private int selectedDays = 7;

    public bool NeedsPermission => IsSupported && !HasPermission && !IsLoading && !HasError;
    public bool IsUnsupported => !IsSupported && !IsLoading;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsEmpty => HasPermission && !IsLoading && !HasError && Applications.Count == 0;
    public bool HasContent => HasPermission && !IsLoading && !HasError && Applications.Count > 0;
    public bool IsDaySelected => SelectedDays == 1;
    public bool IsWeekSelected => SelectedDays == 7;
    public bool IsMonthSelected => SelectedDays == 30;

    partial void OnIsLoadingChanged(bool value) => NotifyStates();
    partial void OnHasPermissionChanged(bool value) => NotifyStates();
    partial void OnErrorMessageChanged(string value) => NotifyStates();
    partial void OnSelectedDaysChanged(int value)
    {
        OnPropertyChanged(nameof(IsDaySelected));
        OnPropertyChanged(nameof(IsWeekSelected));
        OnPropertyChanged(nameof(IsMonthSelected));
    }

    [RelayCommand] public Task LoadAsync() => LoadCoreAsync(true);
    [RelayCommand] private Task RefreshAsync() => LoadCoreAsync(false);
    [RelayCommand] private Task OpenPermissionAsync() => service.OpenPermissionSettingsAsync();

    [RelayCommand]
    private async Task SelectPeriodAsync(string? days)
    {
        if (!int.TryParse(days, out var value) || value == SelectedDays) return;
        SelectedDays = value;
        await LoadCoreAsync(true);
    }

    private async Task LoadCoreAsync(bool showLoading)
    {
        if (!await _gate.WaitAsync(0)) return;
        try
        {
            if (showLoading) IsLoading = true; else IsRefreshing = true;
            ErrorMessage = string.Empty;
            HasPermission = IsSupported && await service.HasPermissionAsync();
            if (!HasPermission)
            {
                Applications.Clear(); DailyUsage.Clear();
                return;
            }

            var report = await service.GetReportAsync(SelectedDays);
            Apply(report);
        }
        catch (Exception ex)
        {
            ErrorMessage = "No pudimos leer las estadísticas del dispositivo.";
            System.Diagnostics.Trace.WriteLine($"[PS-APP-USAGE] load: {ex}");
        }
        finally
        {
            IsLoading = false; IsRefreshing = false; _gate.Release(); NotifyStates();
        }
    }

    private void Apply(AppUsageReport report)
    {
        Applications.Clear();
        foreach (var item in report.Applications.Take(50))
            Applications.Add(AppUsageRow.From(item));

        var maxDayTicks = Math.Max(1, report.DailyUsage.Max(x => x.Duration.Ticks));
        DailyUsage.Clear();
        foreach (var item in report.DailyUsage)
            DailyUsage.Add(DailyUsageRow.From(item, maxDayTicks));

        TotalTimeText = FormatDuration(report.TotalTime);
        TopAppText = report.Applications.FirstOrDefault() is { } top
            ? $"{top.Name} · {FormatDuration(top.Duration)}" : "Sin datos todavía";
        PeriodText = SelectedDays switch { 1 => "Hoy", 7 => "Últimos 7 días", _ => "Últimos 30 días" };
        RecommendationText = BuildRecommendation(report);
        NotifyStates();
    }

    private string BuildRecommendation(AppUsageReport report)
    {
        if (report.Applications.Count == 0) return "Usa tu dispositivo normalmente y vuelve más tarde.";
        var dailyAverage = report.TotalTime.TotalMinutes / SelectedDays;
        var top = report.Applications[0];
        var share = report.TotalTime.Ticks == 0 ? 0 : (double)top.Duration.Ticks / report.TotalTime.Ticks;
        if (dailyAverage >= 360) return "Tu promedio supera las 6 horas. Prueba una pausa breve entre bloques de estudio.";
        if (share >= .4 && top.Duration.TotalMinutes >= 60)
            return $"{top.Name} concentra gran parte de tu uso. Define momentos concretos para revisarla.";
        var distracting = report.Applications.Where(x => x.Category is "Social" or "Entretenimiento").Sum(x => x.Duration.TotalMinutes) / SelectedDays;
        if (distracting >= 120) return "Entretenimiento y redes ocupan más de 2 horas al día. Un Pomodoro antes de abrirlas puede ayudarte.";
        return "Tu uso se ve equilibrado. Mantén espacios sin pantalla antes de dormir y durante tus bloques de foco.";
    }

    private static string FormatDuration(TimeSpan value) => value.TotalHours >= 1
        ? $"{(int)value.TotalHours} h {value.Minutes} min" : $"{Math.Max(0, (int)value.TotalMinutes)} min";

    private void NotifyStates()
    {
        OnPropertyChanged(nameof(NeedsPermission));
        OnPropertyChanged(nameof(IsUnsupported));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasContent));
    }
}

public sealed record AppUsageRow(string Name, string Metadata, string DurationText, byte[]? IconPng)
{
    public static AppUsageRow From(AppUsageEntry item) => new(
        item.Name,
        item.LastUsed is null ? item.Category : $"{item.Category} · {item.LastUsed:dd MMM, HH:mm}",
        AppUsagePageViewModelFormat.Duration(item.Duration),
        item.IconPng);
}

public sealed record DailyUsageRow(string Day, string DurationText, double Progress)
{
    public static DailyUsageRow From(DailyUsageEntry item, long maxTicks) => new(
        item.Date.ToString("ddd").TrimEnd('.'),
        AppUsagePageViewModelFormat.Duration(item.Duration),
        Math.Clamp((double)item.Duration.Ticks / maxTicks, 0, 1));
}

internal static class AppUsagePageViewModelFormat
{
    public static string Duration(TimeSpan value) => value.TotalHours >= 1
        ? $"{(int)value.TotalHours} h {value.Minutes} min" : $"{Math.Max(0, (int)value.TotalMinutes)} min";
}
